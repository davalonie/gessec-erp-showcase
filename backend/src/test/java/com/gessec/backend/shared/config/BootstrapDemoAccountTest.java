package com.gessec.backend.shared.config;

import com.gessec.backend.modules.cuenta.domain.CuentaEntity;
import com.gessec.backend.modules.cuenta.domain.Rol;
import com.gessec.backend.modules.cuenta.repository.CuentaRepository;
import org.junit.jupiter.api.Test;
import org.springframework.security.crypto.password.PasswordEncoder;

import java.util.Optional;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.mockito.ArgumentMatchers.any;
import static org.mockito.Mockito.mock;
import static org.mockito.Mockito.never;
import static org.mockito.Mockito.verify;
import static org.mockito.Mockito.when;

class BootstrapDemoAccountTest {

    @Test
    void creaUnaCuentaDemoSinForzarCambioDePassword() {
        CuentaRepository repository = mock(CuentaRepository.class);
        PasswordEncoder encoder = mock(PasswordEncoder.class);
        when(repository.findByUsername("demo")).thenReturn(Optional.empty());
        when(encoder.encode("password-demo-segura")).thenReturn("hash");
        when(repository.save(any(CuentaEntity.class))).thenAnswer(invocation -> invocation.getArgument(0));

        new BootstrapDemoAccount(repository, encoder, "demo", "password-demo-segura").run();

        var captor = org.mockito.ArgumentCaptor.forClass(CuentaEntity.class);
        verify(repository).save(captor.capture());
        assertEquals(Rol.ROLE_DEMO, captor.getValue().getAuthority());
        assertFalse(captor.getValue().getCambiarContraseña());
    }

    @Test
    void noSobrescribeUnaCuentaExistenteConOtroRol() {
        CuentaRepository repository = mock(CuentaRepository.class);
        PasswordEncoder encoder = mock(PasswordEncoder.class);
        CuentaEntity existing = CuentaEntity.builder()
                .username("demo")
                .authority(Rol.ROLE_OPERADOR)
                .build();
        when(repository.findByUsername("demo")).thenReturn(Optional.of(existing));

        BootstrapDemoAccount bootstrap =
                new BootstrapDemoAccount(repository, encoder, "demo", "password-demo-segura");

        assertThrows(IllegalStateException.class, bootstrap::run);
        verify(repository, never()).save(any());
    }
}
