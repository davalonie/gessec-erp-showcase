package com.gessec.backend.modules.zona.service;

import com.gessec.backend.modules.zona.domain.ResidenciaEntity;
import com.gessec.backend.modules.zona.dto.residencia.ResidenciaCreateDto;
import com.gessec.backend.modules.zona.dto.residencia.ResidenciaDto;
import com.gessec.backend.modules.zona.dto.residencia.ResidenciaUpdateDto;
import com.gessec.backend.shared.utils.commoninterfaces.ServiceInterface;

import java.util.List;

public interface ResidenciaService
        extends ServiceInterface<ResidenciaEntity, ResidenciaDto, ResidenciaCreateDto, ResidenciaUpdateDto, Long> {

    List<ResidenciaDto> getByUrbanizacion(Long urbanizacionId);

}
