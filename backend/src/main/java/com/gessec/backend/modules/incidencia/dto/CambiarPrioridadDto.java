package com.gessec.backend.modules.incidencia.dto;

import com.gessec.backend.modules.incidencia.domain.TipoPrioridad;
import jakarta.validation.constraints.NotNull;

public record CambiarPrioridadDto(@NotNull TipoPrioridad prioridad) { }
