package com.gessec.backend.shared.validation;

import jakarta.validation.ConstraintValidator;
import jakarta.validation.ConstraintValidatorContext;
import java.util.Locale;

public class DniNieValidator implements ConstraintValidator<DniNie, String> {
    private static final String LETRAS = "TRWAGMYFPDXBNJZSQVHLCKE";

    @Override
    public boolean isValid(String value, ConstraintValidatorContext context) {
        if (value == null || value.isBlank()) return true;
        String normalized = value.replace(" ", "").replace("-", "").toUpperCase(Locale.ROOT);
        if (!normalized.matches("(?:[0-9]{8}|[XYZ][0-9]{7})[A-Z]")) return false;
        char first = normalized.charAt(0);
        String digits = Character.isDigit(first) ? normalized.substring(0, 8)
                : (first == 'X' ? "0" : first == 'Y' ? "1" : "2") + normalized.substring(1, 8);
        return normalized.charAt(8) == LETRAS.charAt(Integer.parseInt(digits) % 23);
    }
}
