package com.gessec.backend.shared.audit;

import java.time.Instant;

public record EstadoBajaDto(boolean enAlta, Instant fechaBaja, String motivoBaja, String autorBaja) { }
