package com.gessec.backend.shared.websocket;

import org.springframework.security.core.Authentication;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

import java.util.Map;

@RestController
@RequestMapping("/api/v1/websocket")
public class WebSocketTicketController {
    private final WebSocketTicketService tickets;

    public WebSocketTicketController(WebSocketTicketService tickets) { this.tickets = tickets; }

    @PostMapping("/ticket")
    public Map<String, Object> create(Authentication authentication) {
        return Map.of("ticket", tickets.create(authentication), "expiresInSeconds", 30);
    }
}
