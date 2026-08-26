package com.gessec.backend.shared.config;

import com.gessec.backend.shared.security.jwt.JwtService;
import lombok.RequiredArgsConstructor;
import org.springframework.messaging.Message;
import org.springframework.messaging.MessageChannel;
import org.springframework.messaging.simp.SimpMessageType;
import org.springframework.messaging.simp.stomp.StompCommand;
import org.springframework.messaging.simp.stomp.StompHeaderAccessor;
import org.springframework.messaging.support.ChannelInterceptor;
import org.springframework.messaging.support.MessageHeaderAccessor;
import org.springframework.security.access.AccessDeniedException;
import org.springframework.security.authentication.UsernamePasswordAuthenticationToken;
import org.springframework.security.core.Authentication;
import org.springframework.security.core.userdetails.UserDetails;
import org.springframework.security.core.userdetails.UserDetailsService;
import org.springframework.stereotype.Component;

import java.security.Principal;
import java.util.Set;
import com.gessec.backend.shared.websocket.WebSocketTicketService;

@Component
@RequiredArgsConstructor
public class WebSocketAuthChannelInterceptor implements ChannelInterceptor {

    private static final Set<String> ROLES_PERMITIDOS = Set.of(
            "ROLE_ADMIN", "ROLE_OPERADOR", "ROLE_JEFE_SEGURIDAD", "ROLE_DEMO"
    );

    private final JwtService jwtService;
    private final UserDetailsService userDetailsService;
    private final WebSocketTicketService ticketService;

    @Override
    public Message<?> preSend(Message<?> message, MessageChannel channel) {
        StompHeaderAccessor accessor = MessageHeaderAccessor.getAccessor(message, StompHeaderAccessor.class);
        if (accessor == null) {
            return message;
        }
        StompCommand command = accessor.getCommand();

        if (command == null) {
            return message;
        }

        if (StompCommand.CONNECT.equals(command)) {
            Authentication authentication = authentication(accessor);
            requireAllowedRole(authentication);
            accessor.setUser(authentication);
        } else if (StompCommand.SUBSCRIBE.equals(command)) {
            requireAllowedRole(asAuthentication(accessor.getUser()));
            if (!"/topic/alarmas".equals(accessor.getDestination())) {
                throw new AccessDeniedException("Suscripción STOMP no permitida");
            }
        } else if (SimpMessageType.MESSAGE.equals(accessor.getMessageType())) {
            throw new AccessDeniedException("Los clientes no pueden publicar mensajes STOMP");
        }

        return message;
    }

    private Authentication authentication(StompHeaderAccessor accessor) {
        Authentication existing = asAuthentication(accessor.getUser());
        if (existing != null && existing.isAuthenticated()) {
            return existing;
        }

        String authorization = accessor.getFirstNativeHeader("Authorization");
        String ticket = accessor.getFirstNativeHeader("ticket");
        if (ticket != null) {
            Authentication fromTicket = ticketService.consume(ticket);
            if (fromTicket != null) return fromTicket;
        }
        if (authorization == null || !authorization.startsWith("Bearer ")) {
            throw new AccessDeniedException("JWT obligatorio para conectar por WebSocket");
        }

        try {
            String token = authorization.substring(7);
            UserDetails user = userDetailsService.loadUserByUsername(jwtService.extractUsername(token));
            if (!jwtService.isTokenValid(token, user)) {
                throw new AccessDeniedException("JWT no válido para WebSocket");
            }
            return new UsernamePasswordAuthenticationToken(user, null, user.getAuthorities());
        } catch (RuntimeException exception) {
            throw new AccessDeniedException("JWT no válido para WebSocket", exception);
        }
    }

    private Authentication asAuthentication(Principal principal) {
        return principal instanceof Authentication authentication ? authentication : null;
    }

    private void requireAllowedRole(Authentication authentication) {
        if (authentication == null || !authentication.isAuthenticated()
                || authentication.getAuthorities().stream()
                .noneMatch(authority -> ROLES_PERMITIDOS.contains(authority.getAuthority()))) {
            throw new AccessDeniedException("Rol no autorizado para WebSocket");
        }
    }
}
