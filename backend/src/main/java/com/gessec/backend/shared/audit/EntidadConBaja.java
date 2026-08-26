package com.gessec.backend.shared.audit;

import java.time.Instant;

/** Contrato común para maestros que conservan su historial al dejar de operar. */
public interface EntidadConBaja {
    boolean isEnAlta();
    void setEnAlta(boolean enAlta);
    Instant getFechaBaja();
    void setFechaBaja(Instant fechaBaja);
    String getMotivoBaja();
    void setMotivoBaja(String motivoBaja);
    String getAutorBaja();
    void setAutorBaja(String autorBaja);
}
