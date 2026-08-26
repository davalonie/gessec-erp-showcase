package com.gessec.backend.modules.cuadrante.dto;

import com.gessec.backend.modules.patrulla.dto.PatrullaDto;
import com.gessec.backend.modules.urbanizacion.dto.UrbanizacionDto;

import java.util.List;

/** Datos necesarios para representar el cuadrante en una única petición. */
public record CuadranteDto(
        List<UrbanizacionDto> urbanizaciones,
        List<PatrullaDto> patrullas
) {
}
