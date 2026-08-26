package com.gessec.backend.shared.exception;

public class IncompatibleSubtypeException extends RuntimeException {
    public IncompatibleSubtypeException(String message) {
        super(message);
    }
}