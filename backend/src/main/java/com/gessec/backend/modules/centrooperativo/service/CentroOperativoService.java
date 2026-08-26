package com.gessec.backend.modules.centrooperativo.service;

import com.gessec.backend.modules.centrooperativo.dto.IncidenciaTelefonoRequest;
import com.gessec.backend.modules.centrooperativo.dto.IncidenciaTelefonoResponse;
import com.gessec.backend.modules.centrooperativo.dto.ResidenteTelefonoDto;
import com.gessec.backend.modules.centrooperativo.repository.CentroOperativoJdbcRepository;
import com.gessec.backend.modules.cuenta.domain.CuentaEntity;
import com.gessec.backend.modules.cuenta.repository.CuentaRepository;
import com.gessec.backend.modules.incidencia.domain.IncidenciaEntity;
import com.gessec.backend.modules.incidencia.domain.TipoPrioridad;
import com.gessec.backend.modules.incidencia.repository.IncidenciaRepository;
import com.gessec.backend.modules.llamada.domain.LlamadaEntity;
import com.gessec.backend.modules.llamada.repository.LlamadaRepository;
import com.gessec.backend.modules.residente.domain.ResidenteEntity;
import com.gessec.backend.modules.residente.repository.ResidenteRepository;
import com.gessec.backend.modules.zona.domain.ZonaEntity;
import com.gessec.backend.modules.zona.domain.ResidenciaEntity;
import com.gessec.backend.modules.zona.domain.ZonaComunEntity;
import com.gessec.backend.modules.zona.repository.ZonaRepository;
import com.gessec.backend.shared.cache.ListadoCacheService;
import tools.jackson.databind.JsonNode;
import tools.jackson.databind.ObjectMapper;
import jakarta.transaction.Transactional;
import lombok.RequiredArgsConstructor;
import org.springframework.http.HttpStatus;
import org.springframework.security.core.Authentication;
import org.springframework.stereotype.Service;
import com.gessec.backend.shared.exception.DomainException;

import java.time.LocalDateTime;
import java.time.Clock;
import java.util.List;

@Service
@RequiredArgsConstructor
public class CentroOperativoService {
    private final ResidenteRepository residenteRepository;
    private final CuentaRepository cuentaRepository;
    private final LlamadaRepository llamadaRepository;
    private final IncidenciaRepository incidenciaRepository;
    private final ZonaRepository zonaRepository;
    private final ListadoCacheService cache;
    private final CentroOperativoJdbcRepository centroRepository;
    private final ObjectMapper objectMapper;
    private final Clock clock;

    public JsonNode resumen() {
        return objectMapper.readTree(centroRepository.resumen(LocalDateTime.now(clock)));
    }

    @Transactional
    public ResidenteTelefonoDto buscarResidente(String telefono) {
        return dto(residenteUnico(telefono));
    }

    @Transactional
    public IncidenciaTelefonoResponse registrarIncidencia(
            IncidenciaTelefonoRequest request, Authentication authentication) {
        ResidenteEntity residente = residenteOpcional(request.telefono());
        ZonaEntity zona;
        if (residente != null) {
            zona = residente.getResidencia();
        } else if (request.zonaId() != null) {
            zona = zonaRepository.findById(request.zonaId())
                    .orElseThrow(() -> new DomainException(HttpStatus.NOT_FOUND, "La zona seleccionada no existe."));
        } else {
            throw new DomainException(HttpStatus.BAD_REQUEST,
                    "Selecciona una ubicación para la incidencia del teléfono no registrado.");
        }

        CuentaEntity cuenta = cuentaRepository.findByUsername(authentication.getName())
                .orElseThrow(() -> new DomainException(HttpStatus.UNAUTHORIZED, "Cuenta no encontrada."));

        LlamadaEntity llamada = new LlamadaEntity();
        llamada.setMomento(LocalDateTime.now(clock));
        llamada.setOperador(cuenta.getEmpleado());
        llamada.setResidente(residente);
        llamada.setTelefono(request.telefono().trim());
        llamada.setDescripcion(limpiar(request.descripcion()));
        llamada.setNotificante(residente == null ? limpiar(request.notificante()) : null);
        llamada.setDuracion(request.duracion() == null ? 0 : request.duracion());
        llamada = llamadaRepository.save(llamada);

        IncidenciaEntity incidencia = new IncidenciaEntity();
        incidencia.setEvento(llamada);
        incidencia.setZona(zona);
        incidencia.setTipo(request.tipo());
        incidencia.setPrioridad(request.prioridad() == null ? TipoPrioridad.MEDIA : request.prioridad());
        incidencia.setDescripcion(limpiar(request.descripcion()));
        incidencia.setDescripcionZona(switch (zona) {
            case ResidenciaEntity residencia -> residencia.getDireccion();
            case ZonaComunEntity comun -> comun.getDescripcion();
            default -> null;
        });
        incidencia.setAutoAsignada(false);
        incidencia = incidenciaRepository.save(incidencia);

        cache.invalidar(com.gessec.backend.shared.cache.ModuloCache.LLAMADAS);
        cache.invalidar(com.gessec.backend.shared.cache.ModuloCache.INCIDENCIAS);

        return new IncidenciaTelefonoResponse(llamada.getId(), incidencia.getId());
    }

    private ResidenteEntity residenteUnico(String telefono) {
        ResidenteEntity residente = residenteOpcional(telefono);
        if (residente == null) {
            throw new DomainException(HttpStatus.NOT_FOUND, "No existe ningún residente con ese teléfono.");
        }
        return residente;
    }

    private ResidenteEntity residenteOpcional(String telefono) {
        String normalizado = telefono == null ? "" : telefono.replaceAll("[^0-9]", "");
        if (normalizado.length() < 6) {
            throw new DomainException(HttpStatus.BAD_REQUEST, "Introduzca un teléfono válido.");
        }
        List<ResidenteEntity> encontrados = residenteRepository.findByTelefonoNormalizado(normalizado);
        if (encontrados.isEmpty()) {
            return null;
        }
        if (encontrados.size() > 1) {
            throw new DomainException(HttpStatus.CONFLICT,
                    "Hay varios residentes con ese teléfono; búsquelos desde Residentes.");
        }
        return encontrados.getFirst();
    }

    private static ResidenteTelefonoDto dto(ResidenteEntity residente) {
        return new ResidenteTelefonoDto(
                residente.getId(),
                (residente.getNombre() + " " + residente.getApellidos()).trim(),
                residente.getTelefono(),
                residente.getResidencia().getId(),
                residente.getResidencia().getDireccion(),
                residente.getResidencia().getUrbanizacion().getNombre());
    }

    private static String limpiar(String texto) {
        return texto == null || texto.isBlank() ? null : texto.trim();
    }
}
