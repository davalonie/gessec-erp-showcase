package com.gessec.backend.shared.cache;

import org.junit.jupiter.api.Test;
import java.time.Duration;
import java.util.concurrent.atomic.AtomicInteger;
import static org.assertj.core.api.Assertions.assertThat;

class ListadoCacheServiceTest {
    @Test
    void reutilizaValorEInvalidaPorModulo() {
        ListadoCacheService cache = new ListadoCacheService(Duration.ofMinutes(1), 10);
        AtomicInteger cargas = new AtomicInteger();
        assertThat(cache.obtener("incidencias:resumen", cargas::incrementAndGet)).isEqualTo(1);
        assertThat(cache.obtener("incidencias:resumen", cargas::incrementAndGet)).isEqualTo(1);
        cache.invalidar(ModuloCache.INCIDENCIAS);
        assertThat(cache.obtener("incidencias:resumen", cargas::incrementAndGet)).isEqualTo(2);
        assertThat(cache.metricas().aciertos()).isEqualTo(1);
    }
}
