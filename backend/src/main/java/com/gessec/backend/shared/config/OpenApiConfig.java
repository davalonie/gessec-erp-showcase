package com.gessec.backend.shared.config;

import io.swagger.v3.oas.annotations.OpenAPIDefinition;
import io.swagger.v3.oas.annotations.info.Info;
import io.swagger.v3.oas.annotations.security.SecurityRequirement;
import io.swagger.v3.oas.annotations.security.SecurityScheme;
import io.swagger.v3.oas.annotations.tags.Tag;
import io.swagger.v3.oas.annotations.enums.SecuritySchemeType;
import org.springdoc.core.customizers.OperationCustomizer;
import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Configuration;

import java.util.List;

@Configuration
@OpenAPIDefinition(
        info = @Info(
                title = "GessSec API",
                version = "1.0",
                description = "API REST del sistema GessSec para la gestión de seguridad, "
                        + "alarmas, incidencias, personal, patrullas, urbanizaciones e informes."
        ),
        tags = {
                @Tag(name = "Autenticación", description = "Inicio de sesión y gestión de credenciales."),
                @Tag(name = "Alarmas"),
                @Tag(name = "Activaciones de alarmas"),
                @Tag(name = "Incidencias"),
                @Tag(name = "Llamadas"),
                @Tag(name = "Patrullas"),
                @Tag(name = "Empleados"),
                @Tag(name = "Cuentas"),
                @Tag(name = "Habilitaciones"),
                @Tag(name = "Disponibilidades"),
                @Tag(name = "Turnos"),
                @Tag(name = "Vehículos"),
                @Tag(name = "Actualizaciones de kilometraje"),
                @Tag(name = "Urbanizaciones"),
                @Tag(name = "Zonas y residencias"),
                @Tag(name = "Residentes"),
                @Tag(name = "Contratos"),
                @Tag(name = "Informes"),
                @Tag(name = "Otros endpoints")
        },
        security = @SecurityRequirement(name = "bearerAuth")
)
@SecurityScheme(
        name = "bearerAuth",
        description = "Introduce el JWT obtenido en POST /api/v1/auth/login. No añadas el prefijo Bearer.",
        type = SecuritySchemeType.HTTP,
        scheme = "bearer",
        bearerFormat = "JWT"
)
public class OpenApiConfig {

    @Bean
    public OperationCustomizer nombresDeEndpoints() {
        return (operation, handlerMethod) -> {
            operation.setTags(List.of(nombreEndpoint(handlerMethod.getBeanType())));
            return operation;
        };
    }

    private String nombreEndpoint(Class<?> controllerType) {
        String paquete = controllerType.getPackageName();

        if (paquete.contains(".shared.security.auth")) return "Autenticación";
        if (paquete.contains(".modules.actualizacionkilometraje.")) return "Actualizaciones de kilometraje";
        if (paquete.contains(".modules.alarmaactiva.")) return "Activaciones de alarmas";
        if (paquete.contains(".modules.alarma.")) return "Alarmas";
        if (paquete.contains(".modules.contrato.")) return "Contratos";
        if (paquete.contains(".modules.cuenta.")) return "Cuentas";
        if (paquete.contains(".modules.disponibilidad.")) return "Disponibilidades";
        if (paquete.contains(".modules.empleado.")) return "Empleados";
        if (paquete.contains(".modules.habilitacion.")) return "Habilitaciones";
        if (paquete.contains(".modules.incidencia.")) return "Incidencias";
        if (paquete.contains(".modules.informe.")) return "Informes";
        if (paquete.contains(".modules.llamada.")) return "Llamadas";
        if (paquete.contains(".modules.patrulla.")) return "Patrullas";
        if (paquete.contains(".modules.residente.")) return "Residentes";
        if (paquete.contains(".modules.turno.")) return "Turnos";
        if (paquete.contains(".modules.urbanizacion.")) return "Urbanizaciones";
        if (paquete.contains(".modules.vehiculos.")) return "Vehículos";
        if (paquete.contains(".modules.zona.")) return "Zonas y residencias";

        return "Otros endpoints";
    }
}
