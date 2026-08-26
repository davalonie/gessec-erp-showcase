package com.gessec.backend.modules.disponibilidad.service;

import com.gessec.backend.modules.disponibilidad.domain.DisponibilidadEntity;
import com.gessec.backend.modules.disponibilidad.dto.DisponibilidadCreateDto;
import com.gessec.backend.modules.disponibilidad.dto.DisponibilidadDto;
import com.gessec.backend.modules.disponibilidad.dto.DisponibilidadUpdateDto;
import com.gessec.backend.shared.utils.commoninterfaces.ServiceInterface;

import java.util.List;

public interface DisponibilidadService
        extends ServiceInterface<DisponibilidadEntity, DisponibilidadDto, DisponibilidadCreateDto, DisponibilidadUpdateDto, Long> {

    List<DisponibilidadDto> getDisponibilidadesAsociatedWithEmpleado(Long id);

}
