package com.gessec.backend.shared.config;

import com.gessec.backend.modules.cuenta.domain.CuentaEntity;
import com.gessec.backend.modules.cuenta.domain.Rol;
import com.gessec.backend.modules.cuenta.repository.CuentaRepository;
import lombok.RequiredArgsConstructor;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.boot.CommandLineRunner;
import org.springframework.core.annotation.Order;
import org.springframework.security.crypto.password.PasswordEncoder;
import org.springframework.stereotype.Component;

@RequiredArgsConstructor
@Component
@Order(1)
public class BootstrapAdminAcc implements CommandLineRunner {

    private final CuentaRepository cuentaRepository;
    private final PasswordEncoder passwordEncoder;

    @Value("${admin.bootstrap.username}")
    private String adminUsername;

    @Value("${admin.bootstrap.password}")
    private String adminPassword;

    @Override
    public void run(String... args) throws Exception {
        if(cuentaRepository.count() > 0) return;

        CuentaEntity cuentaEntity = CuentaEntity.builder()
                .username(adminUsername)
                .password(passwordEncoder.encode(adminPassword))
                .authority(Rol.ROLE_ADMIN)
                .cambiarContraseña(true)
                .activa(true)
                .build();

        cuentaRepository.save(cuentaEntity);

        System.out.println("Cuenta admin creada");
    }
}
