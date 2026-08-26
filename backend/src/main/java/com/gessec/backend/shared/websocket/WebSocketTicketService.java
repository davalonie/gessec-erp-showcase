package com.gessec.backend.shared.websocket;

import org.springframework.security.core.Authentication;
import org.springframework.stereotype.Service;

import java.time.Instant;
import java.time.Clock;
import java.util.UUID;
import java.util.concurrent.ConcurrentHashMap;

@Service
public class WebSocketTicketService {
    private final ConcurrentHashMap<String, Ticket> tickets = new ConcurrentHashMap<>();
    private final Clock clock;

    public WebSocketTicketService(Clock clock) { this.clock = clock; }

    public String create(Authentication authentication) {
        tickets.entrySet().removeIf(entry -> entry.getValue().expiresAt.isBefore(clock.instant()));
        String value = UUID.randomUUID().toString();
        tickets.put(value, new Ticket(authentication, clock.instant().plusSeconds(30)));
        return value;
    }

    public Authentication consume(String value) {
        Ticket ticket = value == null ? null : tickets.remove(value);
        return ticket != null && ticket.expiresAt.isAfter(clock.instant()) ? ticket.authentication : null;
    }

    private record Ticket(Authentication authentication, Instant expiresAt) { }
}
