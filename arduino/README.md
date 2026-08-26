# Firmware de alarma ESP8266

Publica una activación en `mqtt.gessec.netsistemas.com:8883` mediante MQTT sobre
TLS. El certificado se valida contra Root YR, encadenada a ISRG Root X1, y la hora se obtiene por NTP;
el firmware nunca utiliza `setInsecure()`.

## Preparación

1. Instale Arduino IDE y el soporte de placas ESP8266.
2. Abra `alarma/alarma.ino` desde Arduino IDE.
3. Instale `PubSubClient` 2.8 y `DHT sensor library` de Adafruit desde el gestor
   de bibliotecas (Arduino IDE instalará también `Adafruit Unified Sensor`).
4. Copie `alarma/secrets.example.h` como `alarma/secrets.h`.
5. Configure Wi-Fi, credenciales MQTT, los cuatro identificadores, los umbrales
   y un `MQTT_CLIENT_ID` único.
6. Compruebe que los cuatro identificadores corresponden a alarmas activas en GESSEC.

Las credenciales no deben añadirse a Git. Para el piloto todavía se usa el
usuario MQTT configurado en RabbitMQ; antes de desplegar varios dispositivos se
deben crear credenciales revocables por alarma o por instalación.

## Compilar, cargar y observar

Seleccione `NodeMCU 1.0 (ESP-12E Module)` y el puerto USB de la placa. Use
**Verificar** para compilar, **Subir** para grabar el firmware y abra el monitor
serie a `115200` baudios para observar la conexión.

La placa configurada es NodeMCU 1.0 (ESP-12E). No use los pines `S0`, `S1` y
`S2`: están conectados a la memoria flash del ESP8266.

Abra el **Monitor serie** de Arduino IDE a `115200` baudios. Cada 2,5 segundos
aparecerá una línea `[sensores]` con el estado del botón y del PIR, la lectura
bruta del agua entre 0 y 1023, la temperatura en grados Celsius y la humedad
relativa. Estas lecturas permiten ajustar los umbrales de `secrets.h`.

| Alarma | Módulo | Conexión de señal |
| --- | --- | --- |
| Pánico | Pulsador | `D2`, pulsador entre pin y GND |
| Movimiento | HC-SR501 | `D5` |
| Agua | Water Level Detection Sensor | `A0` |
| Temperatura/humedad | DHT11 | `D6` |

Alimente el DHT11 a 3,3 V. El HC-SR501 puede alimentarse desde `VIN/5V`, pero su
salida va directamente a `D5`. Conecte todas las masas a GND. Verifique que la
salida analógica del sensor de agua no supere el máximo admitido por `A0` en su
modelo concreto de placa; no conecte 5 V a una entrada del ESP8266.

Cada evento genera `ALARMA_<id>` en el topic `alarmas`. Movimiento solo se
activa en el flanco de detección; agua y ambiente permanecen enclavados hasta
bajar de sus umbrales de rearme. Si MQTT está caído, se conserva una activación
pendiente por cada sensor en RAM y se publica al reconectar; un reinicio antes
de publicarla sí la pierde.

## Smoke test

1. Verifique en el monitor serie los mensajes `[wifi]`, `[ntp]` y
   `[mqtt] Conectado mediante TLS`.
2. Abra Centro operativo y confirme `Tiempo real: Activo`.
3. Pruebe por separado el botón, el movimiento, el agua y los umbrales del DHT11.
4. Compruebe para cada uno una sola activación en PostgreSQL y su aparición en Web.
5. Mantenga cada condición activa: no debe generar activaciones repetidas.
6. Retire la condición y compruebe en el monitor serie que el sensor se rearma.
7. Corte y recupere Wi-Fi; el firmware debe reconectar con backoff y publicar
   las activaciones pendientes.

Si falla, recopile el código MQTT `rc`, los logs de `rabbitmq` y `backend`, y el
estado de los contenedores. Nunca publique `secrets.h` ni copie contraseñas en
capturas o logs.
