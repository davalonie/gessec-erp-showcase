package com.gessec.backend.shared.config;


import com.gessec.backend.shared.security.SecurityProblemWriter;
import com.gessec.backend.shared.security.jwt.JwtService;
import io.jsonwebtoken.ExpiredJwtException;
import io.jsonwebtoken.JwtException;
import io.jsonwebtoken.MalformedJwtException;
import io.jsonwebtoken.UnsupportedJwtException;
import io.jsonwebtoken.security.SignatureException;
import jakarta.servlet.FilterChain;
import jakarta.servlet.ServletException;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import lombok.RequiredArgsConstructor;
import org.springframework.security.authentication.UsernamePasswordAuthenticationToken;

import org.springframework.security.core.context.SecurityContextHolder;
import org.springframework.security.core.userdetails.UserDetails;
import org.springframework.security.core.userdetails.UserDetailsService;
import org.springframework.security.core.userdetails.UsernameNotFoundException;
import org.springframework.stereotype.Service;
import org.springframework.web.filter.OncePerRequestFilter;

import java.io.IOException;

@RequiredArgsConstructor
@Service
public class JwtAuthenticacionFilter extends OncePerRequestFilter {

    private final JwtService jwtService;

    private final UserDetailsService userDetailsService;

    private final SecurityProblemWriter problemWriter;

    protected void doFilterInternal(HttpServletRequest request,
                                    HttpServletResponse response,
                                    FilterChain filterChain)
                                    throws IOException, ServletException {

        String authHeader = request.getHeader("Authorization");

        // si no hay cabecera o no empieza por "Bearer ", esta petición no trae token
        if (authHeader == null || !authHeader.startsWith("Bearer ")) {
            filterChain.doFilter(request, response);   // deja pasar y sal
            return;
        }

        // aquí ya es seguro: sabemos que empieza por "Bearer "
        try {
            String token = authHeader.substring(7);
            String username = jwtService.extractUsername(token);

            if (username != null && SecurityContextHolder.getContext().getAuthentication() == null) {
                UserDetails userDetails = userDetailsService.loadUserByUsername(username);

                if (!userDetails.isEnabled()) {
                    responderError(request, response, "Cuenta desactivada",
                            "La cuenta asociada al token está desactivada.");
                    return;
                }

                if (jwtService.isTokenValid(token, userDetails)) {
                    UsernamePasswordAuthenticationToken authToken =
                            new UsernamePasswordAuthenticationToken(
                                    userDetails,                    // el principal (quién es)
                                    null,                           // credentials: null, ya no hace falta la contraseña
                                    userDetails.getAuthorities()    // sus roles/authorities
                            );

                    SecurityContextHolder.getContext().setAuthentication(authToken);
                }
            }
        } catch (ExpiredJwtException exception) {
            responderError(request, response, "Token JWT expirado",
                    "El token ha expirado. Inicia sesión de nuevo.");
            return;
        } catch (SignatureException exception) {
            responderError(request, response, "Firma JWT inválida",
                    "No se puede verificar la autenticidad del token.");
            return;
        } catch (MalformedJwtException | UnsupportedJwtException | IllegalArgumentException exception) {
            responderError(request, response, "Token JWT inválido",
                    "El token Bearer no tiene un formato válido o no está soportado.");
            return;
        } catch (UsernameNotFoundException exception) {
            responderError(request, response, "Cuenta no disponible",
                    "La cuenta asociada al token ya no existe.");
            return;
        } catch (JwtException exception) {
            responderError(request, response, "Token JWT inválido",
                    "El token no ha podido validarse.");
            return;
        }

        filterChain.doFilter(request, response);
    }

    private void responderError(HttpServletRequest request, HttpServletResponse response,
                                String title, String detail) throws IOException {
        SecurityContextHolder.clearContext();
        problemWriter.write(request, response, HttpServletResponse.SC_UNAUTHORIZED, title, detail);
    }

}
