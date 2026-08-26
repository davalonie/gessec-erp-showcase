package com.gessec.backend.shared.websocket;

import lombok.RequiredArgsConstructor;
import org.springframework.messaging.simp.SimpMessagingTemplate;
import org.springframework.stereotype.Service;

@RequiredArgsConstructor
@Service
public class WebSocketService {

    private final SimpMessagingTemplate messagingTemplate;

    public void notificarAlarmaActica(Object payload) {
        messagingTemplate.convertAndSend("/topic/alarmas", payload);
    }

}
