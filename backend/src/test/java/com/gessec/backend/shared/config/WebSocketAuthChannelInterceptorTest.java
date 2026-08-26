package com.gessec.backend.shared.config;

import com.gessec.backend.shared.security.jwt.JwtService;
import com.gessec.backend.shared.websocket.WebSocketTicketService;
import org.junit.jupiter.api.Test;
import org.springframework.messaging.Message;
import org.springframework.messaging.simp.stomp.StompCommand;
import org.springframework.messaging.simp.stomp.StompHeaderAccessor;
import org.springframework.messaging.support.MessageBuilder;
import org.springframework.security.authentication.UsernamePasswordAuthenticationToken;
import org.springframework.security.core.Authentication;
import org.springframework.security.core.authority.SimpleGrantedAuthority;
import org.springframework.security.core.userdetails.UserDetailsService;

import java.security.Principal;
import java.util.List;
import java.util.concurrent.atomic.AtomicReference;

import static org.junit.jupiter.api.Assertions.assertDoesNotThrow;
import static org.junit.jupiter.api.Assertions.assertSame;
import static org.mockito.Mockito.mock;
import static org.mockito.Mockito.when;

class WebSocketAuthChannelInterceptorTest {

    @Test
    void demoPuedeSuscribirsePeroNoPublicar() {
        WebSocketAuthChannelInterceptor interceptor = new WebSocketAuthChannelInterceptor(
                mock(JwtService.class), mock(UserDetailsService.class), mock(WebSocketTicketService.class));
        Authentication demo = new UsernamePasswordAuthenticationToken(
                "demo", null, List.of(new SimpleGrantedAuthority("ROLE_DEMO")));

        StompHeaderAccessor subscribe = StompHeaderAccessor.create(StompCommand.SUBSCRIBE);
        subscribe.setDestination("/topic/alarmas");
        subscribe.setUser(demo);
        subscribe.setLeaveMutable(true);
        Message<byte[]> message = MessageBuilder.createMessage(new byte[0], subscribe.getMessageHeaders());

        assertDoesNotThrow(() -> interceptor.preSend(message, null));
    }

    @Test
    void connectConTicketConservaElUsuarioParaLaSuscripcion() {
        JwtService jwtService = mock(JwtService.class);
        UserDetailsService users = mock(UserDetailsService.class);
        WebSocketTicketService tickets = mock(WebSocketTicketService.class);
        WebSocketAuthChannelInterceptor interceptor =
                new WebSocketAuthChannelInterceptor(jwtService, users, tickets);

        Authentication authentication = new UsernamePasswordAuthenticationToken(
                "operador", null, List.of(new SimpleGrantedAuthority("ROLE_OPERADOR")));
        when(tickets.consume("ticket-valido")).thenReturn(authentication);

        AtomicReference<Principal> sessionUser = new AtomicReference<>();
        StompHeaderAccessor connect = StompHeaderAccessor.create(StompCommand.CONNECT);
        connect.setNativeHeader("ticket", "ticket-valido");
        connect.setUserChangeCallback(sessionUser::set);
        connect.setLeaveMutable(true);
        Message<byte[]> connectMessage = MessageBuilder.createMessage(new byte[0], connect.getMessageHeaders());

        Message<?> result = interceptor.preSend(connectMessage, null);

        assertSame(connectMessage, result);
        assertSame(authentication, sessionUser.get());

        StompHeaderAccessor subscribe = StompHeaderAccessor.create(StompCommand.SUBSCRIBE);
        subscribe.setDestination("/topic/alarmas");
        subscribe.setUser(sessionUser.get());
        subscribe.setLeaveMutable(true);
        Message<byte[]> subscribeMessage = MessageBuilder.createMessage(new byte[0], subscribe.getMessageHeaders());

        assertDoesNotThrow(() -> interceptor.preSend(subscribeMessage, null));
    }
}
