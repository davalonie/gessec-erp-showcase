package com.gessec.backend.modules.turno.domain;

import static org.assertj.core.api.Assertions.assertThat;

import java.time.LocalTime;
import org.junit.jupiter.api.Test;

class TipoTurnoTest {

    @Test
    void defineCuatroFranjasConsecutivasDeSeisHoras() {
        assertThat(TipoTurno.MADRUGADA.horaInicio()).isEqualTo(LocalTime.MIDNIGHT);
        assertThat(TipoTurno.MADRUGADA.horaFin()).isEqualTo(LocalTime.of(6, 0));
        assertThat(TipoTurno.MANANA.horaInicio()).isEqualTo(LocalTime.of(6, 0));
        assertThat(TipoTurno.MANANA.horaFin()).isEqualTo(LocalTime.NOON);
        assertThat(TipoTurno.TARDE.horaInicio()).isEqualTo(LocalTime.NOON);
        assertThat(TipoTurno.TARDE.horaFin()).isEqualTo(LocalTime.of(18, 0));
        assertThat(TipoTurno.NOCHE.horaInicio()).isEqualTo(LocalTime.of(18, 0));
        assertThat(TipoTurno.NOCHE.horaFin()).isEqualTo(LocalTime.MIDNIGHT);
    }
}
