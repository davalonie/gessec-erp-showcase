package com.gessec.backend.shared.security.auth;

import com.gessec.backend.shared.config.RateLimitProperties;
import io.github.bucket4j.Bucket;
import org.springframework.http.HttpStatus;
import org.springframework.stereotype.Component;
import com.gessec.backend.shared.exception.DomainException;

import java.util.Locale;
import java.util.concurrent.ConcurrentHashMap;
import java.util.concurrent.ConcurrentMap;

/** Complementa los límites global y por IP del filtro con uno por cuenta. */
@Component
public class LoginRateLimiter {
    private final RateLimitProperties properties;
    private final ConcurrentMap<String, Bucket> users = new ConcurrentHashMap<>();

    public LoginRateLimiter(RateLimitProperties properties) {
        this.properties = properties;
    }

    public void check(String username) {
        String identity = username == null ? "" : username.strip().toLowerCase(Locale.ROOT);
        if (users.size() >= properties.getMaxTrackedIps() && !users.containsKey(identity)) {
            throw rejected();
        }
        Bucket bucket = users.computeIfAbsent(identity, ignored -> Bucket.builder()
                .addLimit(limit -> limit.capacity(properties.getLogin().getCapacity())
                        .refillGreedy(properties.getLogin().getRefillTokens(),
                                properties.getLogin().getRefillPeriod()))
                .build());
        if (!bucket.tryConsume(1)) throw rejected();
    }

    private DomainException rejected() {
        return new DomainException(HttpStatus.TOO_MANY_REQUESTS,
                "Demasiados intentos para esta cuenta; inténtalo más tarde");
    }
}
