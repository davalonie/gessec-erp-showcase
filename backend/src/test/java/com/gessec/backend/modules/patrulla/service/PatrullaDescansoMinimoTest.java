package com.gessec.backend.modules.patrulla.service;

import com.gessec.backend.modules.turno.domain.TurnoEntity;
import org.junit.jupiter.api.Test;

import java.time.LocalDate;
import java.time.LocalTime;

import static org.assertj.core.api.Assertions.assertThat;

class PatrullaDescansoMinimoTest {

    @Test
    void bloqueaIniciosSeparadosPorMenosDe24HorasEnAmbasDirecciones() {
        TurnoEntity manana = turno("2026-08-27", "06:00");

        assertThat(PatrullaServiceImpl.iniciosSeparadosPorMenosDe24Horas(
                manana, turno("2026-08-28", "00:00"))).isTrue();
        assertThat(PatrullaServiceImpl.iniciosSeparadosPorMenosDe24Horas(
                turno("2026-08-26", "12:00"), manana)).isTrue();
    }

    @Test
    void permiteUnNuevoInicioCuandoHanPasado24HorasExactas() {
        assertThat(PatrullaServiceImpl.iniciosSeparadosPorMenosDe24Horas(
                turno("2026-08-27", "18:00"), turno("2026-08-28", "18:00"))).isFalse();
    }

    private static TurnoEntity turno(String fecha, String hora) {
        TurnoEntity turno = new TurnoEntity();
        turno.setFechaInicio(LocalDate.parse(fecha));
        turno.setHoraInicio(LocalTime.parse(hora));
        turno.setHoraFin(LocalTime.parse(hora).plusHours(6));
        return turno;
    }
}
