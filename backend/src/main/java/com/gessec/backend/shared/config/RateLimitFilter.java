package com.gessec.backend.shared.config;

import io.github.bucket4j.Bucket;
import io.github.bucket4j.ConsumptionProbe;
import jakarta.servlet.FilterChain;
import jakarta.servlet.ServletException;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import org.springframework.core.Ordered;
import org.springframework.core.annotation.Order;
import org.springframework.stereotype.Component;
import org.springframework.web.filter.OncePerRequestFilter;

import java.io.IOException;
import java.time.Duration;
import java.util.concurrent.ConcurrentHashMap;
import java.util.concurrent.ConcurrentMap;
import java.util.concurrent.atomic.AtomicLong;

@Component
@Order(Ordered.HIGHEST_PRECEDENCE)
public class RateLimitFilter extends OncePerRequestFilter {

    private static final String RATE_LIMIT_REMAINING = "X-RateLimit-Remaining";
    private static final String RETRY_AFTER = "Retry-After";

    private final RateLimitProperties properties;
    private final ConcurrentMap<String, ClientLimits> clients = new ConcurrentHashMap<>();
    private final AtomicLong requestCounter = new AtomicLong();
    private final Bucket globalBucket;

    public RateLimitFilter(RateLimitProperties properties) {
        this.properties = properties;
        this.globalBucket = createBucket(properties.getGlobal());
    }

    @Override
    protected boolean shouldNotFilter(HttpServletRequest request) {
        return !properties.isEnabled();
    }

    @Override
    protected void doFilterInternal(HttpServletRequest request,
                                    HttpServletResponse response,
                                    FilterChain filterChain)
            throws ServletException, IOException {

        ConsumptionProbe processProbe = globalBucket.tryConsumeAndReturnRemaining(1);
        if (!processProbe.isConsumed()) {
            reject(response, processProbe);
            return;
        }
        ClientLimits limits = limitsFor(clientIp(request));
        if (limits == null) {
            response.setStatus(429);
            response.setHeader(RETRY_AFTER, "60");
            return;
        }

        ConsumptionProbe globalProbe = limits.global.tryConsumeAndReturnRemaining(1);
        if (!globalProbe.isConsumed()) {
            reject(response, globalProbe);
            return;
        }

        ConsumptionProbe activeProbe = globalProbe;
        if (isLogin(request)) {
            ConsumptionProbe loginProbe = limits.login.tryConsumeAndReturnRemaining(1);
            if (!loginProbe.isConsumed()) {
                reject(response, loginProbe);
                return;
            }
            activeProbe = loginProbe;
        }

        response.setHeader(RATE_LIMIT_REMAINING, Long.toString(activeProbe.getRemainingTokens()));
        filterChain.doFilter(request, response);
    }

    private ClientLimits limitsFor(String ip) {
        long now = System.nanoTime();
        cleanExpiredClientsOccasionally(now);

        ClientLimits existing = clients.get(ip);
        if (existing != null) {
            existing.lastAccessNanos = now;
            return existing;
        }

        if (clients.size() >= properties.getMaxTrackedIps()) {
            cleanExpiredClients(now);
            if (clients.size() >= properties.getMaxTrackedIps()) {
                return null;
            }
        }

        ClientLimits created = createClientLimits();
        created.lastAccessNanos = now;
        ClientLimits concurrent = clients.putIfAbsent(ip, created);
        return concurrent == null ? created : concurrent;
    }

    private ClientLimits createClientLimits() {
        return new ClientLimits(
                createBucket(properties.getGlobal()),
                createBucket(properties.getLogin())
        );
    }

    private Bucket createBucket(RateLimitProperties.Limit limit) {
        return Bucket.builder()
                .addLimit(bandwidth -> bandwidth
                        .capacity(limit.getCapacity())
                        .refillGreedy(limit.getRefillTokens(), limit.getRefillPeriod()))
                .build();
    }

    private boolean isLogin(HttpServletRequest request) {
        return "POST".equalsIgnoreCase(request.getMethod())
                && "/api/v1/auth/login".equals(
                        request.getRequestURI().substring(request.getContextPath().length()));
    }

    private String clientIp(HttpServletRequest request) {
        if (properties.isTrustForwardedFor()) {
            String forwardedFor = request.getHeader("X-Forwarded-For");
            if (forwardedFor != null && !forwardedFor.isBlank()) {
                String firstIp = forwardedFor.split(",", 2)[0].trim();
                if (!firstIp.isEmpty() && firstIp.length() <= 64) {
                    return firstIp;
                }
            }
        }
        return request.getRemoteAddr();
    }

    private void reject(HttpServletResponse response, ConsumptionProbe probe) throws IOException {
        long retryAfterSeconds = Math.max(
                1,
                (long) Math.ceil(probe.getNanosToWaitForRefill() / 1_000_000_000.0)
        );

        response.setStatus(429);
        response.setHeader(RETRY_AFTER, Long.toString(retryAfterSeconds));
        response.setHeader(RATE_LIMIT_REMAINING, "0");
        response.setContentType("application/problem+json");
        response.setCharacterEncoding("UTF-8");
        response.getWriter().write("""
                {"title":"Demasiadas solicitudes","status":429,"detail":"Se ha superado temporalmente el límite de solicitudes."}
                """);
    }

    private void cleanExpiredClientsOccasionally(long now) {
        if ((requestCounter.incrementAndGet() & 1023) == 0) {
            cleanExpiredClients(now);
        }
    }

    private void cleanExpiredClients(long now) {
        Duration expiration = properties.getClientExpiration();
        long expirationNanos = expiration.toNanos();
        clients.entrySet().removeIf(entry -> now - entry.getValue().lastAccessNanos > expirationNanos);
    }

    private static final class ClientLimits {
        private final Bucket global;
        private final Bucket login;
        private volatile long lastAccessNanos;

        private ClientLimits(Bucket global, Bucket login) {
            this.global = global;
            this.login = login;
            this.lastAccessNanos = System.nanoTime();
        }
    }
}
