package com.gessec.backend.shared.metrics;

import io.micrometer.core.instrument.MeterRegistry;
import io.micrometer.core.instrument.Timer;
import org.aspectj.lang.ProceedingJoinPoint;
import org.aspectj.lang.annotation.Around;
import org.aspectj.lang.annotation.Aspect;
import org.springframework.stereotype.Component;
import org.springframework.context.annotation.EnableAspectJAutoProxy;

/** Mide por separado el tramo SQL de los listados sin etiquetas de alta cardinalidad. */
@Aspect
@Component
@EnableAspectJAutoProxy
public class JdbcMetricsAspect {
    private final MeterRegistry registry;

    public JdbcMetricsAspect(MeterRegistry registry) {
        this.registry = registry;
    }

    @Around("execution(public * com.gessec.backend.modules..*JdbcRepository.*(..))")
    public Object medir(ProceedingJoinPoint joinPoint) throws Throwable {
        String repositorio = joinPoint.getSignature().getDeclaringType().getSimpleName();
        String operacion = joinPoint.getSignature().getName();
        Timer.Sample sample = Timer.start(registry);
        try {
            return joinPoint.proceed();
        } finally {
            sample.stop(Timer.builder("gessec.sql.duration")
                    .description("Tiempo de consulta y mapeo JDBC")
                    .tag("repository", repositorio)
                    .tag("operation", operacion)
                    .publishPercentileHistogram()
                    .register(registry));
        }
    }
}
