package com.gessec.backend.shared.exception;

import org.springframework.http.HttpStatusCode;

/** Error esperado del dominio, independiente de la capa HTTP. */
public class DomainException extends RuntimeException {
    private final HttpStatusCode status;

    public DomainException(HttpStatusCode status, String message) {
        super(message);
        this.status = status;
    }

    public DomainException(HttpStatusCode status, String message, Throwable cause) {
        super(message, cause);
        this.status = status;
    }

    public HttpStatusCode status() { return status; }
}
