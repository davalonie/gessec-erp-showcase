package com.gessec.backend.shared.config;

import org.springframework.boot.context.properties.ConfigurationProperties;
import org.springframework.stereotype.Component;

import java.time.Duration;

@Component
@ConfigurationProperties(prefix = "rate-limit")
public class RateLimitProperties {

    private boolean enabled = true;
    private boolean trustForwardedFor = false;
    private int maxTrackedIps = 10_000;
    private Duration clientExpiration = Duration.ofMinutes(10);
    private Limit global = new Limit(60, 30, Duration.ofSeconds(1));
    private Limit login = new Limit(5, 5, Duration.ofMinutes(1));

    public boolean isEnabled() {
        return enabled;
    }

    public void setEnabled(boolean enabled) {
        this.enabled = enabled;
    }

    public boolean isTrustForwardedFor() {
        return trustForwardedFor;
    }

    public void setTrustForwardedFor(boolean trustForwardedFor) {
        this.trustForwardedFor = trustForwardedFor;
    }

    public int getMaxTrackedIps() {
        return maxTrackedIps;
    }

    public void setMaxTrackedIps(int maxTrackedIps) {
        this.maxTrackedIps = maxTrackedIps;
    }

    public Duration getClientExpiration() {
        return clientExpiration;
    }

    public void setClientExpiration(Duration clientExpiration) {
        this.clientExpiration = clientExpiration;
    }

    public Limit getGlobal() {
        return global;
    }

    public void setGlobal(Limit global) {
        this.global = global;
    }

    public Limit getLogin() {
        return login;
    }

    public void setLogin(Limit login) {
        this.login = login;
    }

    public static class Limit {
        private long capacity;
        private long refillTokens;
        private Duration refillPeriod;

        public Limit() {
        }

        public Limit(long capacity, long refillTokens, Duration refillPeriod) {
            this.capacity = capacity;
            this.refillTokens = refillTokens;
            this.refillPeriod = refillPeriod;
        }

        public long getCapacity() {
            return capacity;
        }

        public void setCapacity(long capacity) {
            this.capacity = capacity;
        }

        public long getRefillTokens() {
            return refillTokens;
        }

        public void setRefillTokens(long refillTokens) {
            this.refillTokens = refillTokens;
        }

        public Duration getRefillPeriod() {
            return refillPeriod;
        }

        public void setRefillPeriod(Duration refillPeriod) {
            this.refillPeriod = refillPeriod;
        }
    }
}
