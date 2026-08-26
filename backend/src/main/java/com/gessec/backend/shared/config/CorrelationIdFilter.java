package com.gessec.backend.shared.config;

import jakarta.servlet.FilterChain;
import jakarta.servlet.ServletException;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import org.slf4j.MDC;
import org.springframework.stereotype.Component;
import org.springframework.web.filter.OncePerRequestFilter;

import java.io.IOException;
import java.util.UUID;

@Component
public class CorrelationIdFilter extends OncePerRequestFilter {
    public static final String HEADER = "X-Correlation-ID";

    @Override
    protected void doFilterInternal(HttpServletRequest request, HttpServletResponse response,
                                    FilterChain chain) throws ServletException, IOException {
        String supplied = request.getHeader(HEADER);
        String id = supplied != null && supplied.matches("[A-Za-z0-9._-]{8,64}")
                ? supplied : UUID.randomUUID().toString();
        long start = System.nanoTime();
        try (MDC.MDCCloseable ignored = MDC.putCloseable("correlationId", id)) {
            response.setHeader(HEADER, id);
            chain.doFilter(request, response);
            response.setHeader("Server-Timing", "app;dur=" + ((System.nanoTime() - start) / 1_000_000));
        }
    }
}
