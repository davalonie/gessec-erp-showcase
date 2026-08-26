package com.gessec.backend.modules.informe.dto;

import com.fasterxml.jackson.annotation.JsonProperty;
import java.util.List;
import java.util.Map;

public final class InformeDtos {
    private InformeDtos() { }

    public record Listado(boolean ok, List<Archivo> informes) { }
    public record Archivo(String archivo, @JsonProperty("tamano_bytes") long tamanoBytes, String modificado) { }
    public record Trabajo(String id, String estado, String mensaje, Generado resultado) { }
    public record Generado(boolean ok, String tipo, String desde, String hasta, String archivo,
                           String descarga, @JsonProperty("generado_en") String generadoEn,
                           boolean reutilizado, Map<String, Object> resumen) { }
}
