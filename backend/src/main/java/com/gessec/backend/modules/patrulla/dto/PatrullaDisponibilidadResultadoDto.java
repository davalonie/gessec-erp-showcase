package com.gessec.backend.modules.patrulla.dto;

import java.util.Set;

public record PatrullaDisponibilidadResultadoDto(
        int indice,
        Set<Long> vehiculoIdsOcupados,
        Set<Long> empleadoIdsOcupados) { }
