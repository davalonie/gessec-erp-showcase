package com.gessec.backend.modules.alarmaactiva.domain;

public enum EstadoActivacion {

    RECIBIDA,
    VERIFICANDO,
    CONFIRMADA,
    EN_CURSO,
    FALSA,        // terminal
    RESUELTA      // terminal

}
