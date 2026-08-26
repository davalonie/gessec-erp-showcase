package com.gessec.backend.shared.audit;

import com.gessec.backend.modules.vehiculos.domain.VehiculoEntity;
import com.gessec.backend.modules.vehiculos.mapper.VehiculoMapper;
import com.gessec.backend.modules.vehiculos.repository.VehiculoRepository;
import com.gessec.backend.modules.vehiculos.service.VehiculoServiceImpl;
import com.gessec.backend.modules.zona.mapper.ZonaMapper;
import org.junit.jupiter.api.AfterEach;
import org.junit.jupiter.api.Test;
import org.springframework.security.authentication.UsernamePasswordAuthenticationToken;
import org.springframework.security.core.context.SecurityContextHolder;

import java.time.Clock;
import java.util.List;
import java.util.Optional;

import static org.assertj.core.api.Assertions.assertThat;
import static org.mockito.Mockito.*;

class BajaLogicaServiceTest {

    @AfterEach
    void limpiarContexto() { SecurityContextHolder.clearContext(); }

    @Test
    void bajaYReactivacionConservanEntidadYRegistranAuditoria() {
        VehiculoRepository repository = mock(VehiculoRepository.class);
        VehiculoEntity entity = new VehiculoEntity();
        entity.setId(7L);
        entity.setEnAlta(true);
        when(repository.findById(7L)).thenReturn(Optional.of(entity));
        VehiculoServiceImpl service = new VehiculoServiceImpl(repository, mock(VehiculoMapper.class),
                mock(ZonaMapper.class), Clock.systemUTC());
        SecurityContextHolder.getContext().setAuthentication(
                new UsernamePasswordAuthenticationToken("administrador", "n/a", List.of()));

        service.darDeBaja(7L, "Fin de vida útil");

        assertThat(entity.isEnAlta()).isFalse();
        assertThat(entity.getFechaBaja()).isNotNull();
        assertThat(entity.getMotivoBaja()).isEqualTo("Fin de vida útil");
        assertThat(entity.getAutorBaja()).isEqualTo("administrador");
        verify(repository, never()).delete(entity);

        service.reactivar(7L);
        assertThat(entity.isEnAlta()).isTrue();
        assertThat(entity.getFechaBaja()).isNull();
        assertThat(entity.getMotivoBaja()).isNull();
        assertThat(entity.getAutorBaja()).isNull();
    }
}
