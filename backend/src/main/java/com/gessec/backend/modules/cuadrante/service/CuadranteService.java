package com.gessec.backend.modules.cuadrante.service;

import com.gessec.backend.modules.cuadrante.repository.CuadranteJdbcRepository;
import lombok.RequiredArgsConstructor;
import org.springframework.stereotype.Service;
import tools.jackson.databind.JsonNode;
import tools.jackson.databind.ObjectMapper;

import java.time.LocalDate;

@Service
@RequiredArgsConstructor
public class CuadranteService {

    private final CuadranteJdbcRepository repository;
    private final ObjectMapper objectMapper;

    public JsonNode obtener(LocalDate fecha) {
        return objectMapper.readTree(repository.obtener(fecha));
    }

    public JsonNode obtenerSemana(LocalDate fechaInicio) {
        return objectMapper.readTree(repository.obtenerSemana(fechaInicio));
    }
}
