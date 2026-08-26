CREATE TABLE auditoria_acciones (
    id BIGSERIAL PRIMARY KEY,
    momento TIMESTAMPTZ NOT NULL DEFAULT now(),
    usuario VARCHAR(100) NOT NULL,
    metodo VARCHAR(10) NOT NULL,
    recurso VARCHAR(300) NOT NULL,
    resultado INTEGER NOT NULL,
    correlation_id VARCHAR(64) NOT NULL
);
CREATE INDEX ix_auditoria_momento ON auditoria_acciones(momento DESC);
CREATE INDEX ix_auditoria_usuario_momento ON auditoria_acciones(usuario, momento DESC);

CREATE TABLE peticiones_idempotentes (
    usuario VARCHAR(100) NOT NULL,
    clave VARCHAR(100) NOT NULL,
    metodo VARCHAR(10) NOT NULL,
    recurso VARCHAR(300) NOT NULL,
    estado VARCHAR(12) NOT NULL,
    codigo_respuesta INTEGER,
    tipo_contenido VARCHAR(100),
    respuesta BYTEA,
    creada_en TIMESTAMPTZ NOT NULL DEFAULT now(),
    expira_en TIMESTAMPTZ NOT NULL DEFAULT now() + interval '24 hours',
    PRIMARY KEY (usuario, clave),
    CONSTRAINT peticiones_idempotentes_estado_check CHECK (estado IN ('PENDIENTE', 'COMPLETADA'))
);
CREATE INDEX ix_peticiones_idempotentes_expira ON peticiones_idempotentes(expira_en);
