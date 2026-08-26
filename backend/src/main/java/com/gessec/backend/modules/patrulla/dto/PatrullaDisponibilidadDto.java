package com.gessec.backend.modules.patrulla.dto;

import java.util.Set;

public record PatrullaDisponibilidadDto(Set<Long> vehiculoIdsOcupados, Set<Long> empleadoIdsOcupados) { }
