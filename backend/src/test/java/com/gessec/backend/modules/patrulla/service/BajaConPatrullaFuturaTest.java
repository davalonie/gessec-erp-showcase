package com.gessec.backend.modules.patrulla.service;

import com.gessec.backend.modules.empleado.mapper.EmpleadoMapper;
import com.gessec.backend.modules.empleado.repository.EmpleadoRepository;
import com.gessec.backend.modules.empleado.service.EmpleadoServiceImpl;
import com.gessec.backend.modules.urbanizacion.mapper.UrbanizacionMapper;
import com.gessec.backend.modules.urbanizacion.repository.UrbanizacionRepository;
import com.gessec.backend.modules.urbanizacion.service.UrbanizacionServiceImpl;
import com.gessec.backend.modules.vehiculos.mapper.VehiculoMapper;
import com.gessec.backend.modules.vehiculos.repository.VehiculoRepository;
import com.gessec.backend.modules.vehiculos.service.VehiculoServiceImpl;
import com.gessec.backend.modules.zona.mapper.ZonaMapper;
import com.gessec.backend.shared.cache.ListadoCacheService;
import com.gessec.backend.shared.exception.DomainException;
import org.junit.jupiter.api.Test;

import java.time.Clock;
import java.time.Instant;
import java.time.ZoneOffset;

import static org.assertj.core.api.Assertions.assertThatThrownBy;
import static org.mockito.ArgumentMatchers.any;
import static org.mockito.ArgumentMatchers.eq;
import static org.mockito.Mockito.mock;
import static org.mockito.Mockito.never;
import static org.mockito.Mockito.verify;
import static org.mockito.Mockito.when;

class BajaConPatrullaFuturaTest {

    private static final Clock CLOCK = Clock.fixed(
            Instant.parse("2026-08-25T10:00:00Z"), ZoneOffset.UTC);

    @Test
    void bloqueaBajaDeVehiculoPlanificado() {
        VehiculoRepository repository = mock(VehiculoRepository.class);
        when(repository.tienePatrullasFuturas(eq(7L), any())).thenReturn(true);
        VehiculoServiceImpl service = new VehiculoServiceImpl(repository,
                mock(VehiculoMapper.class), mock(ZonaMapper.class), CLOCK);

        assertThatThrownBy(() -> service.darDeBaja(7L, "Renovación"))
                .isInstanceOf(DomainException.class)
                .hasMessageContaining("patrulla en curso o futura");
        verify(repository, never()).save(any());
    }

    @Test
    void bloqueaBajaDeEmpleadoPlanificado() {
        EmpleadoRepository repository = mock(EmpleadoRepository.class);
        when(repository.tienePatrullasFuturas(eq(8L), any())).thenReturn(true);
        EmpleadoServiceImpl service = new EmpleadoServiceImpl(repository,
                mock(EmpleadoMapper.class), mock(ListadoCacheService.class), CLOCK);

        assertThatThrownBy(() -> service.darDeBaja(8L, "Fin de contrato"))
                .isInstanceOf(DomainException.class)
                .hasMessageContaining("patrulla en curso o futura");
        verify(repository, never()).save(any());
    }

    @Test
    void bloqueaBajaDeUrbanizacionPlanificada() {
        UrbanizacionRepository repository = mock(UrbanizacionRepository.class);
        when(repository.tienePatrullasFuturas(eq(9L), any())).thenReturn(true);
        UrbanizacionServiceImpl service = new UrbanizacionServiceImpl(repository,
                mock(UrbanizacionMapper.class), mock(ZonaMapper.class),
                mock(ListadoCacheService.class), CLOCK);

        assertThatThrownBy(() -> service.darDeBaja(9L, "Servicio finalizado"))
                .isInstanceOf(DomainException.class)
                .hasMessageContaining("patrulla en curso o futura");
        verify(repository, never()).save(any());
    }
}
