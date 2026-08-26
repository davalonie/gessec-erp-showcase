package com.gessec.backend.modules.patrulla.service;

import com.gessec.backend.modules.patrulla.domain.PatrullaEntity;
import com.gessec.backend.modules.patrulla.dto.PatrullaCreateDto;
import com.gessec.backend.modules.patrulla.dto.PatrullaDto;
import com.gessec.backend.modules.patrulla.dto.PatrullaUpdateDto;
import com.gessec.backend.shared.utils.commoninterfaces.ServiceInterface;

import java.util.List;

public interface PatrullaService
        extends ServiceInterface<PatrullaEntity, PatrullaDto, PatrullaCreateDto, PatrullaUpdateDto, Long> {

    List<PatrullaDto> getByTurno(Long turnoId);

}
