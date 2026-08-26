package com.gessec.backend.modules.incidencia.dto;

import com.fasterxml.jackson.databind.ObjectMapper;
import com.gessec.backend.modules.incidencia.domain.EstadoIncidencia;
import org.junit.jupiter.api.Test;
import static org.assertj.core.api.Assertions.assertThat;

class IncidenciaContratoJsonTest {
    @Test
    void conservaNombresYEnumsConsumidosPorLaCentralita() throws Exception {
        IncidenciaDto dto = new IncidenciaDto();
        dto.setId(7L);
        dto.setEstado(EstadoIncidencia.EN_LUGAR);
        dto.setTiempoRespuestaObjetivoMinutos(15);
        String json = new ObjectMapper().writeValueAsString(dto);
        assertThat(json).contains("\"id\":7", "\"estado\":\"EN_LUGAR\"",
                "\"tiempoRespuestaObjetivoMinutos\":15");
    }
}
