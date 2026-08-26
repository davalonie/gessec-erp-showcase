package com.gessec.backend.shared.config;

import jakarta.servlet.FilterChain;
import jakarta.servlet.ServletException;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import org.slf4j.Logger;
import org.slf4j.LoggerFactory;
import org.springframework.jdbc.core.JdbcTemplate;
import org.springframework.stereotype.Component;
import org.springframework.web.filter.OncePerRequestFilter;
import org.springframework.web.util.ContentCachingResponseWrapper;

import java.io.IOException;
import java.security.Principal;
import java.util.List;

@Component
public class AuditAndIdempotencyFilter extends OncePerRequestFilter {
    private static final Logger log = LoggerFactory.getLogger(AuditAndIdempotencyFilter.class);
    private static final List<String> MUTATIONS = List.of("POST", "PUT", "PATCH", "DELETE");
    private final JdbcTemplate jdbc;

    public AuditAndIdempotencyFilter(JdbcTemplate jdbc) { this.jdbc = jdbc; }

    @Override
    protected boolean shouldNotFilter(HttpServletRequest request) {
        return !MUTATIONS.contains(request.getMethod()) || !request.getRequestURI().startsWith("/api/v1/");
    }

    @Override
    protected void doFilterInternal(HttpServletRequest request, HttpServletResponse response,
                                    FilterChain chain) throws ServletException, IOException {
        Principal principal = request.getUserPrincipal();
        String user = principal == null ? "anonimo" : principal.getName();
        String key = request.getHeader("Idempotency-Key");
        boolean idempotent = "POST".equals(request.getMethod()) && key != null
                && key.matches("[A-Za-z0-9._:-]{8,100}") && !request.getRequestURI().endsWith("/auth/login");
        if (idempotent && replayOrReserve(user, key, request, response)) return;

        ContentCachingResponseWrapper wrapped = new ContentCachingResponseWrapper(response);
        try {
            chain.doFilter(request, wrapped);
            if (idempotent && wrapped.getStatus() < 500) complete(user, key, request, wrapped);
            else if (idempotent) release(user, key);
            audit(user, request, wrapped);
        } finally {
            wrapped.copyBodyToResponse();
        }
    }

    private boolean replayOrReserve(String user, String key, HttpServletRequest req,
                                    HttpServletResponse res) throws IOException {
        List<StoredResponse> found = jdbc.query("""
                SELECT estado,codigo_respuesta,tipo_contenido,respuesta FROM peticiones_idempotentes
                WHERE usuario=? AND clave=? AND expira_en>now()
                """, (rs, n) -> new StoredResponse(rs.getString(1), rs.getObject(2, Integer.class),
                rs.getString(3), rs.getBytes(4)), user, key);
        if (!found.isEmpty()) {
            StoredResponse stored = found.getFirst();
            if ("COMPLETADA".equals(stored.state)) {
                res.setStatus(stored.status);
                if (stored.contentType != null) res.setContentType(stored.contentType);
                if (stored.body != null) res.getOutputStream().write(stored.body);
            } else {
                res.setStatus(409);
                res.setHeader("Retry-After", "2");
            }
            return true;
        }
        try {
            jdbc.update("""
                    INSERT INTO peticiones_idempotentes(usuario,clave,metodo,recurso,estado)
                    VALUES (?,?,?,?, 'PENDIENTE')
                    """, user, key, req.getMethod(), req.getRequestURI());
            return false;
        } catch (RuntimeException race) {
            res.setStatus(409);
            res.setHeader("Retry-After", "2");
            return true;
        }
    }

    private void complete(String user, String key, HttpServletRequest req, ContentCachingResponseWrapper res) {
        jdbc.update("""
                UPDATE peticiones_idempotentes SET estado='COMPLETADA',codigo_respuesta=?,tipo_contenido=?,respuesta=?
                WHERE usuario=? AND clave=? AND metodo=? AND recurso=?
                """, res.getStatus(), res.getContentType(), res.getContentAsByteArray(), user, key,
                req.getMethod(), req.getRequestURI());
    }

    private void release(String user, String key) {
        jdbc.update("DELETE FROM peticiones_idempotentes WHERE usuario=? AND clave=?", user, key);
    }

    private void audit(String user, HttpServletRequest req, HttpServletResponse res) {
        try {
            jdbc.update("""
                    INSERT INTO auditoria_acciones(usuario,metodo,recurso,resultado,correlation_id)
                    VALUES (?,?,?,?,?)
                    """, user, req.getMethod(), req.getRequestURI(), res.getStatus(),
                    res.getHeader(CorrelationIdFilter.HEADER));
        } catch (RuntimeException exc) {
            log.error("No se pudo persistir la auditoría HTTP", exc);
        }
    }

    private record StoredResponse(String state, Integer status, String contentType, byte[] body) { }
}
