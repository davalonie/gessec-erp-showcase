# GESSEC ERP

> **Repositorio de exposición**
>
> GESSEC comenzó como un proyecto académico de la asignatura **Fundamentos de Ingeniería del Software**, centrado en el análisis de requisitos y el diseño mediante UML. Posteriormente continué su desarrollo por iniciativa propia hasta convertirlo en una aplicación funcional con backend desplegado en AWS, cliente web y aplicación de escritorio.
>
> Este repositorio contiene una instantánea pública y saneada del proyecto. No incluye el historial del repositorio original, credenciales, secretos ni configuraciones privadas.

## Arquitectura

- `frontend/centralita`: aplicación de escritorio .NET/Avalonia.
- `frontend/centralita.Web`: piloto Blazor Interactive Server complementario a Desktop.
- `frontend/centralita.Shared` y `frontend/centralita.ApiClient`: contratos neutrales y clientes REST/STOMP por sesión.
- `backend`: API REST `/api/v1`, WebSocket STOMP, reglas de negocio y Flyway.
- `reports`: generación asíncrona de informes, accesible solo desde el backend.
- `docker-compose.yml`: entorno local; los releases sustituyen los `build` por imágenes firmadas.
- `scripts/test`: datos de prueba que exigen activación explícita.

PostgreSQL es la fuente de verdad. Los instantes se almacenan en UTC y la
centralita los presenta en la zona configurada. RabbitMQ distribuye eventos de
alarmas y el backend expone al cliente las notificaciones STOMP.

## Requisitos

Docker Compose es suficiente para el servidor. Para desarrollo independiente:
Java 21, .NET 10 y Python 3.12.

Las variables se proporcionan mediante el gestor de entorno del despliegue; no
se mantiene un `.env.example`. Las familias obligatorias son:

- `SPRING_DATASOURCE_*` y `REPORTS_DB_*` para PostgreSQL externo;
- `RABBITMQ_*` y `SPRING_RABBITMQ_*`;
- `JWT_SECRET`, `JWT_ISSUER`, `JWT_AUDIENCE`, `JWT_EXPIRATION`;
- `ADMIN_ACC_*`, la cuenta opcional `DEMO_ACC_*`, `REPORTS_INTERNAL_TOKEN`, URLs y zonas horarias;
- configuración de rate limiting, WebSocket y circuit breaker indicada en Compose.

Los secretos deben generarse fuera del repositorio. `JWT_SECRET` es Base64 con
un mínimo de 256 bits y el backend falla al arrancar si es inseguro.

## Arranque local

`docker-compose.yml` es el entorno de desarrollo (builds, bind mounts y puertos
locales). `compose.prod.yml` es el contrato de producción: exige imágenes por
digest en `BACKEND_IMAGE`, `REPORTS_IMAGE` y `TRAEFIK_IMAGE`, usa volúmenes
nombrados, publica la API exclusivamente mediante Traefik en HTTPS y no publica
directamente el backend, RabbitMQ, Prometheus ni Grafana. PostgreSQL es externo
y se configura mediante `SPRING_DATASOURCE_*` y `REPORTS_DB_*`.

```bash
docker compose config
docker compose up --build -d
docker compose ps
```

Liveness/readiness:

- backend: `/actuator/health/liveness` y `/actuator/health/readiness`;
- informes: `/health/live` y `/health/ready`.
- web: `/health/live` y `/health/ready` (readiness incluye el backend).

El piloto Web se despliega deliberadamente con una sola réplica Web y una sola
réplica backend: tickets, sesiones Web y broker STOMP viven en memoria. La cookie
solo contiene una clave opaca; el JWT permanece en el servidor. Reiniciar Web
cierra sus sesiones, y Desktop continúa siendo el rollback inmediato. No escale
horizontalmente hasta incorporar ticket store y broker distribuidos.

El usuario local `gessec_report` se crea durante la primera inicialización de
PostgreSQL. Para una DB externa, un administrador ejecuta antes del despliegue:

```bash
psql "$ADMIN_DATABASE_URL" -v report_password='SECRETO' \
  -f scripts/db/crear_usuario_informes.sql
```

## Pruebas y calidad

```bash
cd backend && ./mvnw verify spotbugs:check
dotnet build frontend/centralita/centralita.csproj
dotnet test frontend/centralita.Shared.Tests/centralita.Shared.Tests.csproj
dotnet test frontend/centralita.ApiClient.Tests/centralita.ApiClient.Tests.csproj
dotnet test frontend/centralita.Web.Tests/centralita.Web.Tests.csproj -m:1
ruff check reports && pytest
git diff --check
```

CI ejecuta estas comprobaciones, Gitleaks, validación de Compose y construcción
de imágenes. `scripts/ci/smoke_test.sh` valida un despliegue ya levantado.

El cliente C# del contrato se regenera desde OpenAPI con
`scripts/openapi/generar_cliente.sh` una vez arrancado el backend con Swagger
habilitado. El resultado queda en `frontend/centralita/Generated/Api`.

## Migraciones y datos

Flyway aplica migraciones hacia delante. No debe editarse una migración ya
desplegada. Los scripts `carga_realista.sql`, `carga_rendimiento.sql` y
`dataset_determinista.sql` son exclusivamente demo/pruebas y requieren la
opción explícita indicada dentro de cada fichero.

Antes de desplegar: backup verificado, migración en staging, smoke test y plan
de restauración de [backup y recuperación](docs/backup-restauracion.md).

## Roles

- `ADMIN`: administración completa.
- `OPERADOR`: centro de control y consultas necesarias.
- `JEFE_SEGURIDAD`: operación de incidencias, patrullas, alarmas y cuadrante;
  no administra cuentas, empleados ni contratos.
- `DEMO`: consulta de la API y recepción de eventos en tiempo real; no puede
  crear, modificar, eliminar, generar informes ni cambiar su contraseña.

## Releases

`scripts/release/crear_release.sh VERSION` exige un commit limpio y sincronizado,
ejecuta las validaciones locales y publica el tag. Ese tag activa GitHub Actions,
que construye y escanea las imágenes `linux/amd64`, las publica en GHCR, genera
los SBOM, las firma mediante OIDC y crea la GitHub Release. No requiere `CR_PAT`
ni autenticación de Cosign en el navegador. Véase
[recuperación parcial](docs/recuperacion-release.md).

El ZIP de servidor incluye `.env.example`. En el servidor, cópielo como `.env`,
sustituya todos los valores `CAMBIAR_*` y ejecute:

```bash
docker compose --profile observability up -d
```

El perfil arranca también Prometheus y Grafana. Ambos escuchan únicamente en
localhost del VPS (`9090` y `3000`); para abrir Grafana sin exponerlo a Internet:

```bash
ssh -L 3000:127.0.0.1:3000 ec2-user@SERVIDOR
```

Después visite `http://localhost:3000`. El actualizador activa este perfil de
forma automática.

Para actualizar una instalación existente en AWS, copie manualmente
`scripts/server/actualizar_gessec.sh` al directorio del servidor con el nombre
`actualizar.sh` y ejecute:

```bash
./actualizar.sh 0.6.4 --check
./actualizar.sh 0.6.4
```

El actualizador descarga el ZIP, el manifest y su bundle Sigstore desde GitHub
Releases. Antes de descomprimir nada verifica con Cosign que el manifest fue
firmado con la clave de releases de GESSEC fijada en el propio actualizador o,
cuando se ejecuta GitHub Actions, mediante OIDC por `.github/workflows/release.yml`
para el tag solicitado. Después comprueba que el SHA-256 del ZIP coincide con el
incluido en ese manifest firmado.
Después señala variables nuevas antes de modificar nada, conserva los volúmenes y el
`.env`, actualiza los digests de imagen y espera a que los contenedores estén
sanos. Las copias de configuración quedan en `backups/update-*`; la base de
datos externa no forma parte de este proceso. Si el repositorio es privado y
no encuentra credenciales válidas, solicita de forma oculta un token con
permiso `Contents: read`; se utiliza solo durante esa ejecución y no se guarda.
Para ejecutar el actualizador deben estar instalados `curl`, `jq` y `cosign`;
la ausencia de cualquiera de ellos o un fallo de firma cancela la instalación.

## Diagnóstico

- Use el `X-Correlation-ID` de la respuesta para relacionar backend e informes.
- No copie al usuario excepciones, SQL, tokens, NIF o teléfonos.
- Consulte `docker compose logs --tail 200 SERVICIO` y los health checks antes de reiniciar.
