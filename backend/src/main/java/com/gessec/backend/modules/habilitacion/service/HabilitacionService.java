package com.gessec.backend.modules.habilitacion.service;

import com.gessec.backend.modules.habilitacion.domain.HabilitacionEntity;
import com.gessec.backend.modules.habilitacion.dto.HabilitacionCreateDto;
import com.gessec.backend.modules.habilitacion.dto.HabilitacionDto;
import com.gessec.backend.modules.habilitacion.dto.HabilitacionUpdateDto;
import com.gessec.backend.modules.zona.dto.zona.ZonaDto;
import com.gessec.backend.shared.utils.commoninterfaces.ServiceInterface;

import java.util.List;

public interface HabilitacionService
        extends ServiceInterface<HabilitacionEntity, HabilitacionDto, HabilitacionCreateDto, HabilitacionUpdateDto, Long> {

    List<HabilitacionDto> getHabilitacionesAsociatedWithEmpleado(Long id);

    List<HabilitacionDto> getProximasACaducar(int dias);

}
