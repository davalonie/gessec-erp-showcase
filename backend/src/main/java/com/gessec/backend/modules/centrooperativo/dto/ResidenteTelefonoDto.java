package com.gessec.backend.modules.centrooperativo.dto;

public record ResidenteTelefonoDto(
        Long id,
        String nombreCompleto,
        String telefono,
        Long residenciaId,
        String direccion,
        String urbanizacion
) {}
