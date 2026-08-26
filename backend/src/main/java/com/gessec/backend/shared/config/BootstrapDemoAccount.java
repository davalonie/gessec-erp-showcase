package com.gessec.backend.shared.config;

import com.gessec.backend.modules.cuenta.domain.CuentaEntity;
import com.gessec.backend.modules.cuenta.domain.Rol;
import com.gessec.backend.modules.cuenta.repository.CuentaRepository;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.boot.CommandLineRunner;
import org.springframework.boot.autoconfigure.condition.ConditionalOnProperty;
import org.springframework.core.annotation.Order;
import org.springframework.security.crypto.password.PasswordEncoder;
import org.springframework.stereotype.Component;

@Component
@Order(2)
@ConditionalOnProperty(name = "demo-account.enabled", havingValue = "true")
public class BootstrapDemoAccount implements CommandLineRunner {

    private final CuentaRepository cuentaRepository;
    private final PasswordEncoder passwordEncoder;
    private final String username;
    private final String password;

    public BootstrapDemoAccount(
            CuentaRepository cuentaRepository,
            PasswordEncoder passwordEncoder,
            @Value("${demo-account.username}") String username,
            @Value("${demo-account.password}") String password) {
        this.cuentaRepository = cuentaRepository;
        this.passwordEncoder = passwordEncoder;
        this.username = username;
        this.password = password;
    }

    @Override
    public void run(String... args) {
        validateConfiguration();

        cuentaRepository.findByUsername(username).ifPresentOrElse(existing -> {
            if (existing.getAuthority() != Rol.ROLE_DEMO) {
                throw new IllegalStateException(
                        "DEMO_ACC_USUARIO ya pertenece a una cuenta que no es ROLE_DEMO");
            }
        }, () -> cuentaRepository.save(CuentaEntity.builder()
                .username(username)
                .password(passwordEncoder.encode(password))
                .authority(Rol.ROLE_DEMO)
                .cambiarContraseña(false)
                .activa(true)
                .build()));
    }

    private void validateConfiguration() {
        if (username == null || username.isBlank() || username.length() > 30) {
            throw new IllegalStateException("DEMO_ACC_USUARIO debe tener entre 1 y 30 caracteres");
        }
        if (password == null || password.length() < 12 || password.length() > 72) {
            throw new IllegalStateException("DEMO_ACC_PASSWORD debe tener entre 12 y 72 caracteres");
        }
    }
}
