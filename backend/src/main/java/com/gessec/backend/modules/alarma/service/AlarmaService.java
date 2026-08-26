package com.gessec.backend.modules.alarma.service;

import com.gessec.backend.modules.alarma.domain.AlarmaEntity;
import com.gessec.backend.modules.alarma.dto.AlarmaCreateDto;
import com.gessec.backend.modules.alarma.dto.AlarmaDto;
import com.gessec.backend.modules.alarma.dto.AlarmaUpdateDto;
import com.gessec.backend.shared.utils.commonabstracts.AbstractService;
import com.gessec.backend.shared.utils.commoninterfaces.ServiceInterface;

import java.util.List;

public interface AlarmaService
        extends ServiceInterface<AlarmaEntity, AlarmaDto, AlarmaCreateDto, AlarmaUpdateDto, Long> {
}