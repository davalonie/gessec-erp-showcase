package com.gessec.backend.modules.patrulla.repository;

import com.gessec.backend.modules.patrulla.dto.PatrullaDisponibilidadResultadoDto;
import com.gessec.backend.modules.patrulla.dto.PatrullaDisponibilidadSolicitudDto;
import org.junit.jupiter.api.Test;
import org.mockito.ArgumentCaptor;
import org.springframework.jdbc.core.RowCallbackHandler;
import org.springframework.jdbc.core.namedparam.MapSqlParameterSource;
import org.springframework.jdbc.core.namedparam.NamedParameterJdbcTemplate;

import java.time.LocalDate;
import java.time.LocalTime;
import java.util.List;

import static org.assertj.core.api.Assertions.assertThat;
import static org.mockito.ArgumentMatchers.any;
import static org.mockito.Mockito.mock;
import static org.mockito.Mockito.times;
import static org.mockito.Mockito.verify;

class PatrullaDisponibilidadLoteQueryTest {

    @Test
    void resuelveTodosLosIntervalosConUnaSolaConsulta() {
        NamedParameterJdbcTemplate jdbc = mock(NamedParameterJdbcTemplate.class);
        PatrullaDisponibilidadJdbcRepository repository =
                new PatrullaDisponibilidadJdbcRepository(jdbc);

        List<PatrullaDisponibilidadResultadoDto> result = repository.obtenerLote(List.of(
                new PatrullaDisponibilidadSolicitudDto(0, LocalDate.of(2026, 8, 31),
                        LocalTime.of(8, 0), LocalTime.of(16, 0)),
                new PatrullaDisponibilidadSolicitudDto(1, LocalDate.of(2026, 9, 1),
                        LocalTime.of(22, 0), LocalTime.of(6, 0))));

        ArgumentCaptor<String> sql = ArgumentCaptor.forClass(String.class);
        verify(jdbc, times(1)).query(sql.capture(), any(MapSqlParameterSource.class),
                any(RowCallbackHandler.class));
        assertThat(sql.getValue()).contains("WITH solicitudes", "VALUES", ":fecha0", ":fecha1",
                "JOIN disponibilidad");
        assertThat(result).extracting(PatrullaDisponibilidadResultadoDto::indice)
                .containsExactly(0, 1);
    }
}
