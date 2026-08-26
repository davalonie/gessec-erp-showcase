ALTER TABLE cuentas
    DROP CONSTRAINT cuentas_authority_check;

ALTER TABLE cuentas
    ADD CONSTRAINT cuentas_authority_check
        CHECK (authority IN (
            'ROLE_ADMIN',
            'ROLE_JEFE_SEGURIDAD',
            'ROLE_OPERADOR',
            'ROLE_DEMO',
            'ROLE_VIGILANTE',
            'ROLE_RRHH'
        ));
