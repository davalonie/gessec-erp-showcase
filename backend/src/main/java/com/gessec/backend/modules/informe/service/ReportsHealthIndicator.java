package com.gessec.backend.modules.informe.service;

import lombok.RequiredArgsConstructor;
import org.springframework.boot.health.contributor.Health;
import org.springframework.boot.health.contributor.HealthIndicator;
import org.springframework.stereotype.Component;

@Component("reports")
@RequiredArgsConstructor
public class ReportsHealthIndicator implements HealthIndicator {

    private final InformeService informeService;

    @Override
    public Health health() {
        return informeService.saludable()
                ? Health.up().build()
                : Health.down().withDetail("reason", "Servicio de informes no disponible").build();
    }
}
