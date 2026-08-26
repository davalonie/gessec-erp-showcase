package com.gessec.backend.shared.dto;

/** Contrato ligero: no debe interpretarse como detalle completo de empleado. */
public record EmpleadoReferenciaDto(Long id, String nombre, String apellidos) { }
