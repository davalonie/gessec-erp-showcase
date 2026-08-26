package com.gessec.backend.modules.alarmaactiva.consumer;


import com.gessec.backend.modules.alarma.domain.AlarmaEntity;
import com.gessec.backend.modules.alarma.service.AlarmaService;
import com.gessec.backend.modules.alarmaactiva.domain.AlarmaActivaEntity;
import com.gessec.backend.modules.alarmaactiva.domain.EstadoActivacion;
import com.gessec.backend.modules.alarmaactiva.dto.AlarmaActivaCreateDto;
import com.gessec.backend.modules.alarmaactiva.dto.AlarmaActivaDto;
import com.gessec.backend.modules.alarmaactiva.repository.AlarmaActivaRepository;
import com.gessec.backend.modules.alarmaactiva.service.AlarmaActivaService;
import com.gessec.backend.shared.websocket.WebSocketService;
import com.gessec.backend.shared.cache.ListadoCacheService;
import lombok.RequiredArgsConstructor;
import org.springframework.amqp.rabbit.annotation.RabbitListener;
import org.springframework.stereotype.Component;

import java.time.LocalDateTime;
import java.time.Clock;
import java.util.List;

@RequiredArgsConstructor
@Component
public class AlarmaActivaConsumer {

    private final AlarmaActivaService alarmaActivaService;
    private final AlarmaActivaRepository alarmaActivaRepository;
    private final AlarmaService alarmaService;
    private final WebSocketService webSocketService;
    private final ListadoCacheService listadoCacheService;
    private final Clock clock;

    private static final List<EstadoActivacion> ESTADOS_PENDIENTES = List.of(
            EstadoActivacion.RECIBIDA,
            EstadoActivacion.VERIFICANDO,
            EstadoActivacion.CONFIRMADA,
            EstadoActivacion.EN_CURSO
    );

    @RabbitListener(queues = "alarmas")
    public void recieveAlarm(String data){
        String digits = data == null ? "" : data.replaceAll("[^0-9]", "");
        if (digits.isBlank()) {
            throw new IllegalArgumentException("El mensaje de alarma no contiene un identificador válido");
        }
        Long id = Long.parseLong(digits);

        AlarmaEntity alarma = alarmaService.getEntityById(id);

        // Alarma desactivada: no registrar nada.
        if (!Boolean.TRUE.equals(alarma.getActiva())) {
            return;
        }

        // Si ya hay una activación en curso (no resuelta/falsa), no creamos otra, pero
        // registramos el momento de este nuevo disparo en la activación existente.
        List<AlarmaActivaEntity> enCurso =
                alarmaActivaRepository.findByAlarmaIdAndEstadoActivacionIn(id, ESTADOS_PENDIENTES);
        if (!enCurso.isEmpty()) {
            LocalDateTime ahora = LocalDateTime.now(clock);
            for (AlarmaActivaEntity activa : enCurso) {
                activa.setUltimoDisparo(ahora);
            }
            alarmaActivaRepository.saveAll(enCurso);
            listadoCacheService.invalidar(com.gessec.backend.shared.cache.ModuloCache.ACTIVACIONES);
            return;
        }

        AlarmaActivaDto dto = alarmaActivaService.create(AlarmaActivaCreateDto.builder()
                .alarmaId(id)
                .build());

        listadoCacheService.invalidar(com.gessec.backend.shared.cache.ModuloCache.ACTIVACIONES);
        webSocketService.notificarAlarmaActica(dto);
    }

}
