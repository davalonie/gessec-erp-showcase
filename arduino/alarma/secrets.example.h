#pragma once

// Copie este archivo como secrets.h y sustituya todos los valores.
// secrets.h está ignorado por Git y no debe publicarse.
constexpr char WIFI_SSID[] = "CAMBIAR_WIFI";
constexpr char WIFI_PASSWORD[] = "CAMBIAR_PASSWORD_WIFI";

constexpr char MQTT_HOST[] = "mqtt.gessec.netsistemas.com";
constexpr uint16_t MQTT_PORT = 8883;
constexpr char MQTT_USER[] = "gessec";
constexpr char MQTT_PASSWORD[] = "CAMBIAR_PASSWORD_RABBITMQ";

// Los cuatro identificadores deben existir como alarmas activas en GESSEC.
constexpr uint32_t PANIC_ALARM_ID = 1;
constexpr uint32_t MOTION_ALARM_ID = 2;
constexpr uint32_t WATER_ALARM_ID = 3;
constexpr uint32_t ENVIRONMENT_ALARM_ID = 4;

// Umbrales iniciales: ajústelos tras observar las lecturas de sus sensores.
// El umbral de rearme debe ser menor para evitar activaciones repetidas.
constexpr int WATER_ALARM_THRESHOLD = 80;
constexpr int WATER_RESET_THRESHOLD = 60;
constexpr float MAX_TEMPERATURE_C = 35.0;
constexpr float TEMPERATURE_RESET_C = 33.0;
constexpr float MAX_HUMIDITY_PERCENT = 85.0;
constexpr float HUMIDITY_RESET_PERCENT = 80.0;

// Debe ser único entre los dispositivos conectados simultáneamente a RabbitMQ.
constexpr char MQTT_CLIENT_ID[] = "gessec-alarma-001";
