package com.gessec.backend.shared.dto;

/** Proyección de ubicación; nunca representa el detalle editable de una zona. */
public record ZonaReferenciaDto(Long id, UrbanizacionReferenciaDto urbanizacion,
                                String direccion, String descripcion) { }
