package com.gessec.backend.modules.alarmaactiva.dto;

import com.gessec.backend.modules.alarmaactiva.domain.EstadoActivacion;
import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;

import java.time.LocalDateTime;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
public class AlarmaActivaUpdateDto {

    private EstadoActivacion estadoActivacion;

    private LocalDateTime ultimoDisparo;

}
