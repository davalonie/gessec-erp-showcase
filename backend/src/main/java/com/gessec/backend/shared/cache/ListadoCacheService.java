package com.gessec.backend.shared.cache;

import com.github.benmanes.caffeine.cache.Cache;
import com.github.benmanes.caffeine.cache.Caffeine;
import org.springframework.stereotype.Service;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.transaction.support.TransactionSynchronization;
import org.springframework.transaction.support.TransactionSynchronizationManager;

import java.time.Duration;
import java.util.function.Supplier;
import java.util.concurrent.atomic.LongAdder;
import io.micrometer.core.instrument.MeterRegistry;
import io.micrometer.core.instrument.binder.cache.CaffeineCacheMetrics;
import org.springframework.beans.factory.annotation.Autowired;

@Service
public class ListadoCacheService {

    private final Cache<String, Object> cache;
    private final LongAdder aciertos = new LongAdder();
    private final LongAdder fallos = new LongAdder();

    @Autowired
    public ListadoCacheService(
            @Value("${app.cache.listados.ttl:PT5M}") Duration ttl,
            @Value("${app.cache.listados.max-size:100}") long maxSize,
            MeterRegistry registry) {
        cache = Caffeine.newBuilder().expireAfterWrite(ttl).maximumSize(maxSize).recordStats().build();
        CaffeineCacheMetrics.monitor(registry, cache, "listados");
    }

    ListadoCacheService(Duration ttl, long maxSize) {
        cache = Caffeine.newBuilder().expireAfterWrite(ttl).maximumSize(maxSize).recordStats().build();
    }

    @SuppressWarnings("unchecked")
    public <T> T obtener(String clave, Supplier<T> calcular) {
        Object existente = cache.getIfPresent(clave);
        if (existente != null) { aciertos.increment(); return (T) existente; }
        fallos.increment();
        return (T) cache.get(clave, ignorada -> calcular.get());
    }

    private void invalidar(String modulo) {
        Runnable accion = () -> cache.asMap().keySet().removeIf(clave -> clave.startsWith(modulo + ":"));
        if (TransactionSynchronizationManager.isActualTransactionActive()
                && TransactionSynchronizationManager.isSynchronizationActive()) {
            TransactionSynchronizationManager.registerSynchronization(new TransactionSynchronization() {
                @Override public void afterCommit() { accion.run(); }
            });
        } else accion.run();
    }

    public void invalidar(ModuloCache modulo) { invalidar(modulo.prefix()); }

    public Metricas metricas() {
        return new Metricas(aciertos.sum(), fallos.sum(), cache.estimatedSize(), cache.stats().loadCount(),
                cache.stats().totalLoadTime());
    }

    public record Metricas(long aciertos, long fallos, long tamano, long cargas, long tiempoCargaNanos) { }
}
