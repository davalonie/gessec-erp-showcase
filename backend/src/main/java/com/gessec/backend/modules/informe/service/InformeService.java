package com.gessec.backend.modules.informe.service;

import org.springframework.beans.factory.annotation.Value;
import org.springframework.http.HttpHeaders;
import org.springframework.http.HttpStatusCode;
import org.springframework.http.HttpStatus;
import org.springframework.http.MediaType;
import org.springframework.http.ResponseEntity;
import org.springframework.stereotype.Service;
import com.gessec.backend.shared.exception.DomainException;
import org.springframework.web.util.UriUtils;

import java.io.IOException;
import java.io.InputStream;
import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.nio.charset.StandardCharsets;
import java.time.Duration;
import java.util.concurrent.atomic.AtomicInteger;
import java.util.concurrent.atomic.AtomicLong;
import org.slf4j.MDC;
import tools.jackson.databind.ObjectMapper;
import com.gessec.backend.modules.informe.dto.InformeDtos;

@Service
public class InformeService {

    private final HttpClient httpClient;
    private final URI serviceUri;
    private final String internalToken;
    private final int maxResponseBytes;
    private final int failureThreshold;
    private final Duration openDuration;
    private final AtomicInteger consecutiveFailures = new AtomicInteger();
    private final AtomicLong circuitOpenUntilMillis = new AtomicLong();
    private final ObjectMapper objectMapper;

    public InformeService(@Value("${reports.service.url}") String serviceUrl,
                          @Value("${reports.service.internal-token}") String internalToken,
                          @Value("${reports.service.max-response-bytes}") int maxResponseBytes,
                          @Value("${reports.service.circuit.failure-threshold}") int failureThreshold,
                          @Value("${reports.service.circuit.open-duration}") Duration openDuration,
                          ObjectMapper objectMapper) {
        this.httpClient = HttpClient.newBuilder()
                .connectTimeout(Duration.ofSeconds(5))
                // Uvicorn sirve HTTP/1.1. Evita que el cliente intente negociar
                // HTTP/2 mediante h2c y genere "Unsupported upgrade request".
                .version(HttpClient.Version.HTTP_1_1)
                .build();
        this.serviceUri = URI.create(serviceUrl.endsWith("/") ? serviceUrl : serviceUrl + "/");
        this.internalToken = internalToken;
        this.maxResponseBytes = maxResponseBytes;
        this.failureThreshold = failureThreshold;
        this.openDuration = openDuration;
        this.objectMapper = objectMapper;
    }

    public ResponseEntity<InformeDtos.Listado> listar() {
        return enviarJson(request("informes").GET().build(), true, InformeDtos.Listado.class);
    }

    public ResponseEntity<InformeDtos.Trabajo> generar(String desde, String hasta, String semana) {
        String query;
        if (desde != null || hasta != null) {
            StringBuilder params = new StringBuilder("?");
            if (desde != null) {
                params.append("desde=").append(encode(desde));
            }
            if (hasta != null) {
                if (params.length() > 1) params.append('&');
                params.append("hasta=").append(encode(hasta));
            }
            query = params.toString();
        } else {
            query = "?semana=" + encode(semana);
        }

        HttpRequest request = request("informes/semanal" + query)
                .timeout(Duration.ofMinutes(2))
                .POST(HttpRequest.BodyPublishers.noBody())
                .build();
        return enviarJson(request, false, InformeDtos.Trabajo.class);
    }

    public ResponseEntity<byte[]> descargar(String filename) {
        String path = "informes/descargar/" + UriUtils.encodePathSegment(filename, StandardCharsets.UTF_8);
        return enviar(request(path).GET().build(), true);
    }

    public ResponseEntity<InformeDtos.Trabajo> consultarTrabajo(String jobId) {
        String path = "trabajos/" + UriUtils.encodePathSegment(jobId, StandardCharsets.UTF_8);
        return enviarJson(request(path).GET().build(), true, InformeDtos.Trabajo.class);
    }

    private <T> ResponseEntity<T> enviarJson(HttpRequest request, boolean retryable, Class<T> type) {
        ResponseEntity<byte[]> raw = enviar(request, retryable);
        try {
            T body = raw.getBody() == null ? null : objectMapper.readValue(raw.getBody(), type);
            return ResponseEntity.status(raw.getStatusCode()).headers(raw.getHeaders()).body(body);
        } catch (RuntimeException exc) {
            throw unavailable("El servicio de informes devolvió una respuesta no válida.", exc);
        }
    }

    public boolean saludable() {
        try {
            HttpRequest healthRequest = request("health")
                    .timeout(Duration.ofSeconds(3))
                    .GET()
                    .build();
            HttpResponse<Void> response = httpClient.send(healthRequest, HttpResponse.BodyHandlers.discarding());
            return response.statusCode() >= 200 && response.statusCode() < 300;
        } catch (InterruptedException exc) {
            Thread.currentThread().interrupt();
            return false;
        } catch (IOException | IllegalArgumentException exc) {
            return false;
        }
    }

    private ResponseEntity<byte[]> enviar(HttpRequest request, boolean retryable) {
        if (System.currentTimeMillis() < circuitOpenUntilMillis.get()) {
            throw new DomainException(HttpStatus.SERVICE_UNAVAILABLE,
                    "El servicio de informes está temporalmente aislado tras varios fallos.");
        }

        int attempts = retryable ? 2 : 1;
        for (int attempt = 1; attempt <= attempts; attempt++) {
            try {
                HttpResponse<InputStream> response =
                        httpClient.send(request, HttpResponse.BodyHandlers.ofInputStream());
                byte[] body;
                try (InputStream stream = response.body()) {
                    body = stream.readNBytes(maxResponseBytes + 1);
                }
                if (body.length > maxResponseBytes) {
                    throw new IOException("La respuesta de informes supera el tamaño permitido");
                }

                if (response.statusCode() >= 500) {
                    recordFailure();
                    if (attempt < attempts) continue;
                } else {
                    consecutiveFailures.set(0);
                }

                ResponseEntity.BodyBuilder result = ResponseEntity.status(
                        HttpStatusCode.valueOf(response.statusCode()));
                response.headers().firstValue(HttpHeaders.CONTENT_TYPE)
                        .map(MediaType::parseMediaType)
                        .ifPresent(result::contentType);
                response.headers().firstValue(HttpHeaders.CONTENT_DISPOSITION)
                        .ifPresent(value -> result.header(HttpHeaders.CONTENT_DISPOSITION, value));
                return result.body(body);
            } catch (InterruptedException exc) {
                Thread.currentThread().interrupt();
                recordFailure();
                throw unavailable("Se interrumpió la comunicación con el servicio de informes.", exc);
            } catch (IOException | IllegalArgumentException exc) {
                recordFailure();
                if (attempt == attempts) {
                    throw unavailable("El servicio de informes no está disponible.", exc);
                }
            }
        }
        throw unavailable("El servicio de informes no está disponible.", null);
    }

    private HttpRequest.Builder request(String relativePath) {
        HttpRequest.Builder builder = HttpRequest.newBuilder(uri(relativePath))
                .header(HttpHeaders.AUTHORIZATION, "Bearer " + internalToken);
        String correlationId = MDC.get("correlationId");
        if (correlationId != null) builder.header("X-Correlation-ID", correlationId);
        return builder;
    }

    private void recordFailure() {
        if (consecutiveFailures.incrementAndGet() >= failureThreshold) {
            circuitOpenUntilMillis.set(System.currentTimeMillis() + openDuration.toMillis());
            consecutiveFailures.set(0);
        }
    }

    private DomainException unavailable(String detail, Throwable cause) {
        return new DomainException(HttpStatus.BAD_GATEWAY, detail, cause);
    }

    private URI uri(String relativePath) {
        return serviceUri.resolve(relativePath);
    }

    private String encode(String value) {
        return UriUtils.encodeQueryParam(value, StandardCharsets.UTF_8);
    }
}
