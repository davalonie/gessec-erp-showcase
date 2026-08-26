package com.gessec.backend.shared.utils;

import java.util.Locale;

public final class IdentificadorNormalizer {
    private IdentificadorNormalizer() { }

    public static String nif(String value) {
        return value == null ? null : value.replaceAll("\\s+", "").toUpperCase(Locale.ROOT);
    }

    public static String matricula(String value) {
        return value == null ? null : value.replaceAll("[^\\p{Alnum}]", "").toUpperCase(Locale.ROOT);
    }

    public static String telefono(String value) {
        if (value == null) return null;
        String trimmed = value.trim();
        String prefix = trimmed.startsWith("+") ? "+" : "";
        return prefix + trimmed.replaceAll("\\D", "");
    }
}
