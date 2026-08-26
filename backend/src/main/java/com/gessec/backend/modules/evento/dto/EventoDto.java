package com.gessec.backend.modules.evento.dto;

import com.gessec.backend.shared.utils.commoninterfaces.DataTransferObjectInterface;
import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;

import java.time.LocalDateTime;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
public abstract class EventoDto
        implements DataTransferObjectInterface<Long> {

    private Long id;

    private LocalDateTime momento;

}
