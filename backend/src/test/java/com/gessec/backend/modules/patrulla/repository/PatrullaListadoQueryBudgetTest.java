package com.gessec.backend.modules.patrulla.repository;

import org.junit.jupiter.api.Test;
import org.mockito.ArgumentCaptor;
import org.springframework.jdbc.core.RowMapper;
import org.springframework.jdbc.core.namedparam.MapSqlParameterSource;
import org.springframework.jdbc.core.namedparam.NamedParameterJdbcTemplate;

import java.time.LocalDateTime;
import java.util.List;

import static org.assertj.core.api.Assertions.assertThat;
import static org.mockito.ArgumentMatchers.any;
import static org.mockito.Mockito.mock;
import static org.mockito.Mockito.verify;
import static org.mockito.Mockito.when;

class PatrullaListadoQueryBudgetTest {

    @Test
    void paginaAntesDeEjecutarElLateralDeVigilantes() {
        NamedParameterJdbcTemplate jdbc = mock(NamedParameterJdbcTemplate.class);
        when(jdbc.query(any(String.class), any(MapSqlParameterSource.class), any(RowMapper.class)))
                .thenReturn(List.of());

        new PatrullaListadoJdbcRepository(jdbc).buscar(
                null, null, null, null, 0, 20, LocalDateTime.of(2026, 8, 24, 12, 0));

        ArgumentCaptor<String> sql = ArgumentCaptor.forClass(String.class);
        verify(jdbc).query(sql.capture(), any(MapSqlParameterSource.class), any(RowMapper.class));
        String consulta = sql.getValue();
        assertThat(consulta).contains("WITH filtradas AS MATERIALIZED", "FROM pagina pg", "CROSS JOIN total");
        assertThat(consulta.indexOf("LIMIT :limite OFFSET :offset"))
                .isLessThan(consulta.indexOf("LEFT JOIN LATERAL"));
        assertThat(consulta).doesNotContain("COUNT(*) OVER()");
    }
}
