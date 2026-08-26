CREATE SEQUENCE actualizacion_kilometraje_id_seq START WITH 1 INCREMENT BY 1;
CREATE SEQUENCE alarma_id_seq START WITH 1 INCREMENT BY 1;
CREATE SEQUENCE contrato_id_seq START WITH 1 INCREMENT BY 1;
CREATE SEQUENCE cuenta_id_seq START WITH 1 INCREMENT BY 1;
CREATE SEQUENCE disponibilidad_id_seq START WITH 1 INCREMENT BY 1;
CREATE SEQUENCE empleado_id_seq START WITH 1 INCREMENT BY 1;
CREATE SEQUENCE evento_id_seq START WITH 1 INCREMENT BY 1;
CREATE SEQUENCE habilitacion_id_seq START WITH 1 INCREMENT BY 1;
CREATE SEQUENCE incidencia_id_seq START WITH 1 INCREMENT BY 1;
CREATE SEQUENCE patrulla_id_seq START WITH 1 INCREMENT BY 1;
CREATE SEQUENCE residente_id_seq START WITH 1 INCREMENT BY 1;
CREATE SEQUENCE turno_id_seq START WITH 1 INCREMENT BY 1;
CREATE SEQUENCE urbanizacion_id_seq START WITH 1 INCREMENT BY 1;
CREATE SEQUENCE vehiculo_id_seq START WITH 1 INCREMENT BY 1;
CREATE SEQUENCE zona_id_seq START WITH 1 INCREMENT BY 1;

CREATE TABLE urbanizaciones (
    id BIGINT PRIMARY KEY,
    nombre VARCHAR(255) NOT NULL UNIQUE
);

CREATE TABLE zonas (
    id BIGINT PRIMARY KEY,
    urbanizacion_id BIGINT NOT NULL REFERENCES urbanizaciones(id)
);

CREATE TABLE residencias (
    id BIGINT PRIMARY KEY REFERENCES zonas(id),
    direccion VARCHAR(100) NOT NULL
);

CREATE TABLE zonas_comunes (
    id BIGINT PRIMARY KEY REFERENCES zonas(id),
    descripcion VARCHAR(250)
);

CREATE TABLE empleados (
    id BIGINT PRIMARY KEY,
    nif VARCHAR(30) NOT NULL,
    nombre VARCHAR(30) NOT NULL,
    apellidos VARCHAR(50) NOT NULL,
    telefono VARCHAR(30) NOT NULL,
    domicilio VARCHAR(100) NOT NULL,
    fecha_alta_empresa DATE NOT NULL,
    tipo_empleado VARCHAR(30) NOT NULL,
    CONSTRAINT empleados_tipo_empleado_check
        CHECK (tipo_empleado IN ('OPERADOR', 'JEFE_DE_SEGURIDAD', 'RRHH', 'VIGILANTE'))
);

CREATE TABLE cuentas (
    id BIGINT PRIMARY KEY,
    username VARCHAR(30) NOT NULL UNIQUE,
    password VARCHAR(150) NOT NULL,
    activa BOOLEAN DEFAULT TRUE NOT NULL,
    cambiar_contraseña BOOLEAN DEFAULT TRUE NOT NULL,
    authority VARCHAR(30) NOT NULL,
    empleado_id BIGINT UNIQUE REFERENCES empleados(id),
    CONSTRAINT cuentas_authority_check
        CHECK (authority IN ('ROLE_ADMIN', 'ROLE_JEFE_SEGURIDAD', 'ROLE_OPERADOR', 'ROLE_VIGILANTE', 'ROLE_RRHH'))
);

CREATE TABLE residentes (
    id BIGINT PRIMARY KEY,
    nif VARCHAR(30) NOT NULL,
    nombre VARCHAR(30) NOT NULL,
    apellidos VARCHAR(50) NOT NULL,
    telefono VARCHAR(30) NOT NULL,
    residencia_id BIGINT NOT NULL REFERENCES residencias(id)
);

CREATE TABLE vehiculos (
    id BIGINT PRIMARY KEY,
    matricula VARCHAR(7) NOT NULL,
    fecha_matriculacion DATE,
    marca VARCHAR(20) NOT NULL,
    modelo VARCHAR(20) NOT NULL,
    detalles VARCHAR(200)
);

CREATE TABLE turnos (
    id BIGINT PRIMARY KEY,
    fecha_inicio DATE NOT NULL,
    hora_inicio TIME(0) NOT NULL,
    hora_fin TIME(0) NOT NULL,
    tipo_de_turno VARCHAR(20) NOT NULL,
    cantidad_actualizaciones_km INTEGER,
    CONSTRAINT turnos_tipo_de_turno_check
        CHECK (tipo_de_turno IN ('MADRUGADA', 'MANANA', 'TARDE', 'NOCHE'))
);

CREATE TABLE patrullas (
    id BIGINT PRIMARY KEY,
    vehiculo_id BIGINT NOT NULL REFERENCES vehiculos(id),
    turno_id BIGINT NOT NULL REFERENCES turnos(id),
    urbanizacion_id BIGINT NOT NULL REFERENCES urbanizaciones(id),
    vigilante_jefe_id BIGINT NOT NULL REFERENCES empleados(id),
    latitud DOUBLE PRECISION,
    longitud DOUBLE PRECISION
);

CREATE TABLE patrulla_vigilantes (
    patrulla_id BIGINT NOT NULL REFERENCES patrullas(id),
    vigilante_id BIGINT NOT NULL REFERENCES empleados(id)
);

CREATE TABLE contratos (
    id BIGINT PRIMARY KEY,
    num_min_patrullas_semanales INTEGER NOT NULL,
    tiempo_respuesta INTEGER NOT NULL,
    penalizacion_economica DOUBLE PRECISION NOT NULL,
    fecha_contratacion DATE NOT NULL,
    fecha_fin DATE NOT NULL,
    urbanizacion_id BIGINT NOT NULL REFERENCES urbanizaciones(id)
);

CREATE TABLE disponibilidad (
    id BIGINT PRIMARY KEY,
    tipo_disponibilidad VARCHAR(20) NOT NULL,
    fecha_inicio DATE NOT NULL,
    fecha_fin DATE,
    aprobada BOOLEAN NOT NULL,
    empleado_id BIGINT NOT NULL REFERENCES empleados(id),
    CONSTRAINT disponibilidad_tipo_disponibilidad_check
        CHECK (tipo_disponibilidad IN ('BAJA_MEDICA', 'VACACIONES', 'PERMISO', 'EXCEDENCIA', 'EN_ACTIVO', 'BAJA_DEFINITIVA'))
);

CREATE TABLE habilitaciones (
    id BIGINT PRIMARY KEY,
    fecha_obtencion DATE NOT NULL,
    fecha_caducidad DATE NOT NULL,
    categoria_profesional VARCHAR(50) NOT NULL,
    empleado_id BIGINT NOT NULL REFERENCES empleados(id)
);

CREATE TABLE actualizaciones_kilometraje (
    id BIGINT PRIMARY KEY,
    turno_id BIGINT NOT NULL REFERENCES turnos(id),
    kilometros INTEGER NOT NULL,
    momento TIMESTAMP(6) NOT NULL,
    incidencia BOOLEAN DEFAULT FALSE NOT NULL
);

CREATE TABLE eventos (
    id BIGINT PRIMARY KEY,
    momento TIMESTAMP(6) NOT NULL
);

CREATE TABLE llamadas (
    id BIGINT PRIMARY KEY REFERENCES eventos(id),
    operador_id BIGINT NOT NULL REFERENCES empleados(id),
    telefono VARCHAR(20) NOT NULL,
    descripcion VARCHAR(250),
    duracion INTEGER NOT NULL
);

CREATE TABLE alarmas (
    id BIGINT PRIMARY KEY,
    zona_id BIGINT NOT NULL REFERENCES zonas(id),
    tipo_alarma VARCHAR(20) NOT NULL,
    activacion_manual BOOLEAN NOT NULL,
    activa BOOLEAN DEFAULT TRUE NOT NULL,
    latitud DOUBLE PRECISION,
    longitud DOUBLE PRECISION,
    CONSTRAINT alarmas_tipo_alarma_check
        CHECK (tipo_alarma IN ('PANICO', 'INCENDIO', 'HUMO', 'INTRUSION', 'ASISTENCIA_MEDICA', 'AVERIA_TECNICA', 'CAIDA', 'INACTIVIDAD', 'SENSOR', 'TEST'))
);

CREATE TABLE alarmas_activas (
    id BIGINT PRIMARY KEY REFERENCES eventos(id),
    alarma_id BIGINT NOT NULL REFERENCES alarmas(id),
    estado_activacion VARCHAR(20) DEFAULT 'RECIBIDA' NOT NULL,
    ultimo_disparo TIMESTAMP(6) NOT NULL,
    CONSTRAINT alarmas_activas_estado_activacion_check
        CHECK (estado_activacion IN ('RECIBIDA', 'VERIFICANDO', 'CONFIRMADA', 'EN_CURSO', 'FALSA', 'RESUELTA'))
);

CREATE TABLE incidencias (
    id BIGINT PRIMARY KEY,
    evento_id BIGINT NOT NULL REFERENCES eventos(id),
    zona_id BIGINT NOT NULL REFERENCES zonas(id),
    patrulla_id BIGINT REFERENCES patrullas(id),
    tipo VARCHAR(30) NOT NULL,
    prioridad VARCHAR(10),
    descripcion VARCHAR(250),
    descripcion_zona VARCHAR(250),
    auto_asignada BOOLEAN NOT NULL,
    momento_aceptacion_alerta TIMESTAMP(6),
    momento_llegada_lugar TIMESTAMP(6),
    CONSTRAINT incidencias_tipo_check
        CHECK (tipo IN ('ACCIDENTE', 'INUNDACION', 'SOLICITUD_ASISTENCIA', 'ALARMA_ACTIVA', 'OTRO')),
    CONSTRAINT incidencias_prioridad_check CHECK (prioridad IN ('ALTA', 'MEDIA', 'BAJA'))
);
