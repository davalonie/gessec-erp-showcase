package com.gessec.backend.modules.urbanizacion.dto;

import java.time.LocalDate;

public record UrbanizacionListadoDto(
        Long id,
        String nombre,
        int numResidencias,
        int numZonasComunes,
        String contratoEstado,
        LocalDate contratoInicio,
        LocalDate contratoFin,
        Integer numMinPatrullas,
        Integer tiempoRespuesta,
        Double penalizacion
) {}
