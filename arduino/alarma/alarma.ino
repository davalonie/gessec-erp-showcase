#include <ESP8266WiFi.h>
#include <WiFiClientSecureBearSSL.h>
#include <PubSubClient.h>
#include <DHT.h>
#include <time.h>

#include "root_yr.h"
#include "secrets.h"

constexpr uint8_t PIN_BOTON = D2;
constexpr uint8_t PIN_MOVIMIENTO = D5;
constexpr uint8_t PIN_DHT = D6;
constexpr uint8_t PIN_AGUA = A0;
constexpr uint8_t DHT_TYPE = DHT11;
constexpr unsigned long DEBOUNCE_MS = 50;
constexpr unsigned long DHT_READ_MS = 2500;
constexpr unsigned long WIFI_RETRY_MS = 15000;
constexpr unsigned long MQTT_RETRY_MIN_MS = 2000;
constexpr unsigned long MQTT_RETRY_MAX_MS = 30000;
constexpr time_t MIN_VALID_TIME = 1609459200;  // 2021-01-01 UTC
constexpr char MQTT_TOPIC[] = "alarmas";

BearSSL::WiFiClientSecure tlsClient;
BearSSL::X509List trustAnchor(ROOT_YR);
PubSubClient mqttClient(tlsClient);
DHT dht(PIN_DHT, DHT_TYPE);

enum AlarmIndex : uint8_t {
  PANIC_ALARM,
  MOTION_ALARM,
  WATER_ALARM,
  ENVIRONMENT_ALARM,
  ALARM_COUNT
};

const uint32_t ALARM_IDS[ALARM_COUNT] = {
  PANIC_ALARM_ID,
  MOTION_ALARM_ID,
  WATER_ALARM_ID,
  ENVIRONMENT_ALARM_ID
};

const char* const ALARM_NAMES[ALARM_COUNT] = {
  "panico", "movimiento", "agua", "temperatura/humedad"
};

bool pendingAlarms[ALARM_COUNT] = {false, false, false, false};
bool rawButton = HIGH;
bool stableButton = HIGH;
bool previousMotion = LOW;
bool waterActive = false;
bool environmentActive = false;
bool ntpStarted = false;
unsigned long buttonChangedAt = 0;
unsigned long lastDhtReadAt = 0;
unsigned long lastWifiAttemptAt = 0;
unsigned long lastMqttAttemptAt = 0;
unsigned long mqttRetryMs = MQTT_RETRY_MIN_MS;

bool elapsed(unsigned long now, unsigned long since, unsigned long interval) {
  return static_cast<unsigned long>(now - since) >= interval;
}

void startWifi(unsigned long now) {
  lastWifiAttemptAt = now;
  Serial.printf("[wifi] Conectando a %s\n", WIFI_SSID);
  WiFi.disconnect();
  WiFi.begin(WIFI_SSID, WIFI_PASSWORD);
}

void maintainWifi(unsigned long now) {
  if (WiFi.status() == WL_CONNECTED) return;
  if (lastWifiAttemptAt == 0 || elapsed(now, lastWifiAttemptAt, WIFI_RETRY_MS)) {
    startWifi(now);
  }
}

bool clockReady() {
  if (WiFi.status() != WL_CONNECTED) return false;
  if (!ntpStarted) {
    Serial.println("[ntp] Sincronizando hora para validar TLS");
    configTime(0, 0, "pool.ntp.org", "time.nist.gov");
    ntpStarted = true;
  }
  return time(nullptr) >= MIN_VALID_TIME;
}

void maintainMqtt(unsigned long now) {
  if (mqttClient.connected()) {
    mqttClient.loop();
    return;
  }
  if (WiFi.status() != WL_CONNECTED || !clockReady()) return;
  if (lastMqttAttemptAt != 0 && !elapsed(now, lastMqttAttemptAt, mqttRetryMs)) return;

  lastMqttAttemptAt = now;
  Serial.printf("[tls] Conectando a %s:%u\n", MQTT_HOST, MQTT_PORT);
  Serial.printf("[tls] Hora=%ld, memoria libre=%u bytes\n",
                static_cast<long>(time(nullptr)), ESP.getFreeHeap());
  if (!tlsClient.connect(MQTT_HOST, MQTT_PORT)) {
    char tlsError[160];
    int errorCode = tlsClient.getLastSSLError(tlsError, sizeof(tlsError));
    Serial.printf("[tls] Fallo %d: %s; reintento en %lu ms\n",
                  errorCode, tlsError, mqttRetryMs);
    mqttRetryMs = min(mqttRetryMs * 2, MQTT_RETRY_MAX_MS);
    return;
  }

  Serial.printf("[tls] Conectado; iniciando MQTT como %s\n", MQTT_CLIENT_ID);
  if (mqttClient.connect(MQTT_CLIENT_ID, MQTT_USER, MQTT_PASSWORD)) {
    mqttRetryMs = MQTT_RETRY_MIN_MS;
    Serial.println("[mqtt] Conectado mediante TLS");
    return;
  }

  Serial.printf("[mqtt] Fallo rc=%d; reintento en %lu ms\n",
                mqttClient.state(), mqttRetryMs);
  tlsClient.stop();
  mqttRetryMs = min(mqttRetryMs * 2, MQTT_RETRY_MAX_MS);
}

void readButton(unsigned long now) {
  bool current = digitalRead(PIN_BOTON);
  if (current != rawButton) {
    rawButton = current;
    buttonChangedAt = now;
  }
  if (current == stableButton || !elapsed(now, buttonChangedAt, DEBOUNCE_MS)) return;

  stableButton = current;
  if (stableButton == LOW) {
    pendingAlarms[PANIC_ALARM] = true;
    Serial.println("[alarma] Pulsación detectada");
  }
}

void readMotion() {
  bool current = digitalRead(PIN_MOVIMIENTO);
  if (current == HIGH && previousMotion == LOW) {
    pendingAlarms[MOTION_ALARM] = true;
    Serial.println("[alarma] Movimiento detectado");
  }
  previousMotion = current;
}

void readWater() {
  int level = analogRead(PIN_AGUA);
  if (!waterActive && level >= WATER_ALARM_THRESHOLD) {
    waterActive = true;
    pendingAlarms[WATER_ALARM] = true;
    Serial.printf("[alarma] Agua detectada, nivel=%d\n", level);
  } else if (waterActive && level <= WATER_RESET_THRESHOLD) {
    waterActive = false;
    Serial.printf("[sensor] Agua rearmada, nivel=%d\n", level);
  }
}

void readEnvironment(unsigned long now) {
  if (lastDhtReadAt != 0 && !elapsed(now, lastDhtReadAt, DHT_READ_MS)) return;
  lastDhtReadAt = now;

  float humidity = dht.readHumidity();
  float temperature = dht.readTemperature();
  if (isnan(humidity) || isnan(temperature)) {
    Serial.printf("[sensores] boton=%s, movimiento=%s, agua=%d/1023, DHT11=error\n",
                  digitalRead(PIN_BOTON) == LOW ? "ACTIVO" : "inactivo",
                  digitalRead(PIN_MOVIMIENTO) == HIGH ? "ACTIVO" : "inactivo",
                  analogRead(PIN_AGUA));
    return;
  }

  Serial.printf("[sensores] boton=%s, movimiento=%s, agua=%d/1023, temp=%.1f C, humedad=%.1f %%\n",
                digitalRead(PIN_BOTON) == LOW ? "ACTIVO" : "inactivo",
                digitalRead(PIN_MOVIMIENTO) == HIGH ? "ACTIVO" : "inactivo",
                analogRead(PIN_AGUA), temperature, humidity);

  bool alarm = temperature >= MAX_TEMPERATURE_C || humidity >= MAX_HUMIDITY_PERCENT;
  bool reset = temperature <= TEMPERATURE_RESET_C && humidity <= HUMIDITY_RESET_PERCENT;
  if (!environmentActive && alarm) {
    environmentActive = true;
    pendingAlarms[ENVIRONMENT_ALARM] = true;
    Serial.printf("[alarma] Ambiente fuera de rango: %.1f C, %.1f %%\n", temperature, humidity);
  } else if (environmentActive && reset) {
    environmentActive = false;
    Serial.printf("[sensor] Ambiente rearmado: %.1f C, %.1f %%\n", temperature, humidity);
  }
}

void publishPendingAlarms() {
  if (!mqttClient.connected()) return;

  for (uint8_t index = 0; index < ALARM_COUNT; index++) {
    if (!pendingAlarms[index]) continue;

    char payload[32];
    snprintf(payload, sizeof(payload), "ALARMA_%lu",
             static_cast<unsigned long>(ALARM_IDS[index]));
    if (mqttClient.publish(MQTT_TOPIC, payload, false)) {
      pendingAlarms[index] = false;
      Serial.printf("[alarma] %s publicada en %s: %s\n",
                    ALARM_NAMES[index], MQTT_TOPIC, payload);
    } else {
      Serial.printf("[alarma] No se pudo publicar %s; sigue pendiente\n",
                    ALARM_NAMES[index]);
      return;
    }
  }
}

void setup() {
  Serial.begin(115200);
  pinMode(PIN_BOTON, INPUT_PULLUP);
  pinMode(PIN_MOVIMIENTO, INPUT);
  dht.begin();

  WiFi.mode(WIFI_STA);
  WiFi.persistent(false);
  WiFi.setAutoReconnect(true);
  WiFi.setSleepMode(WIFI_NONE_SLEEP);

  tlsClient.setTrustAnchors(&trustAnchor);
  tlsClient.setTimeout(30000);
  mqttClient.setServer(MQTT_HOST, MQTT_PORT);
  mqttClient.setKeepAlive(30);
  mqttClient.setSocketTimeout(10);
  mqttClient.setBufferSize(256);

  startWifi(millis());
}

void loop() {
  unsigned long now = millis();
  readButton(now);
  readMotion();
  readWater();
  readEnvironment(now);
  maintainWifi(now);
  maintainMqtt(now);
  publishPendingAlarms();
  delay(5);
}
