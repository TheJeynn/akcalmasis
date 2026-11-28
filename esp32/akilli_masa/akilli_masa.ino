#include <WiFi.h>
#include <HTTPClient.h>
#include <SPI.h>
#include <MFRC522.h>
#include <ESP32Servo.h>
#include <ArduinoJson.h>
#include "esp_wpa2.h"
#include "secrets.h"   // secrets.example.h dosyasını secrets.h olarak kopyalayın

// =========================================================================
// 1. ÇALIŞMA MODU AYARI (EN ÖNEMLİ AYAR)
// =========================================================================
// true  -> Sunucu (C# Backend) OLMADAN tek başına modül ve Wi-Fi testi yapar.
// false -> C# Backend'e HTTP POST atar ve randevu/Wi-Fi onayını sunucudan alır.
#define STANDALONE_TEST_MODE false

// =========================================================================
// 2. MASA VE AĞ KONFİGÜRASYONU
// =========================================================================
const char* DESK_ID    = "MASA-01"; // 2. ESP32 için "MASA-02" yapın
const char* DESK_NAME  = "Çalışma Masası 1";
const char* SERVER_URL = SERVER_URL_VALUE;

// Sunucu modunda (STANDALONE_TEST_MODE = false) kullanılacak ağ seçimi:
#define USE_EDUROAM false
const char* HOTSPOT_SSID = HOTSPOT_SSID_VALUE;
const char* HOTSPOT_PASS = HOTSPOT_PASS_VALUE;
const char* EDUROAM_SSID = "eduroam";

// =========================================================================
// 3. PİN TANIMLAMALARI VE EŞİK DEĞERLERİ
// =========================================================================
#define RST_PIN       22
#define SS_PIN        5
#define TRIG_PIN      13
#define ECHO_PIN      14
#define PIR_PIN       25
#define LM35_PIN      34   // LM35 VCC -> VIN (5V)! 3.3V'ta yanlış ölçer (min 4V ister)
#define SERVO_PIN     16
#define BTN_BREAK_PIN 32

#define SERVO_UNLOCK_ANGLE 0    // Kilit açık (servo kolu yarık içinde gizli)
#define SERVO_LOCK_ANGLE   90   // Kilit kapalı (servo kolu kartın önünü keser)
#define LEG_DISTANCE_CM    45   // Masa altı bacak algılama sınırı (cm)

// =========================================================================
// 4. NESNELER VE DURUM DEĞİŞKENLERİ
// =========================================================================
MFRC522 rfid(SS_PIN, RST_PIN);
Servo lockServo;

String currentCardUid = "";
int cardMissCounter   = 0;      // Kartın anlık okunamama sayacı (titreme önleyici)
const int CARD_MISS_LIMIT = 3;  // 3 kez üst üste okunmazsa kart çekilmiş sayılır

bool accessGranted  = false;
bool isBreakLocked  = false;
int currentServoPos = -1;

// Kişisel Wi-Fi (SoftAP) Durumu
bool softApActive      = false;
String activeApSsid    = "";
String activeApPass    = "";

// Zamanlayıcılar
unsigned long lastRfidCheckTime = 0;
unsigned long lastTelemetryTime = 0;
unsigned long lastButtonTime    = 0;

const unsigned long RFID_INTERVAL      = 200;  // 200 ms'de bir RFID kontrolü
const unsigned long TELEMETRY_INTERVAL = 2500; // 2.5 sn'de bir raporlama / sunucu isteği

// =========================================================================
// SERVO KONTROL FONKSİYONU (Sadece açı değişince hareket eder)
// =========================================================================
void setServoLock(bool lock) {
  isBreakLocked = lock;
  int targetAngle = lock ? SERVO_LOCK_ANGLE : SERVO_UNLOCK_ANGLE;
  if (currentServoPos != targetAngle) {
    lockServo.write(targetAngle);
    currentServoPos = targetAngle;
    Serial.printf("[SERVO] Kilit Durumu: %s (%d derece)\n", lock ? "KILITLI" : "ACIK", targetAngle);
  }
}

// =========================================================================
// KİŞİSEL WI-FI PAYLAŞIMI (SOFT-AP) YÖNETİMİ
// =========================================================================
void updatePersonalWifi(bool enable, String ssid, String password) {
  if (enable) {
    if (!softApActive || activeApSsid != ssid || activeApPass != password) {
      WiFi.softAP(ssid.c_str(), password.c_str());
      softApActive = true;
      activeApSsid = ssid;
      activeApPass = password;
      Serial.printf("[WIFI-AP] Kisisel Wi-Fi ACILDI -> SSID: %s | Sifre: %s | IP: %s\n",
                    ssid.c_str(), password.c_str(), WiFi.softAPIP().toString().c_str());
    }
  } else {
    if (softApActive) {
      WiFi.softAPdisconnect(true);
      softApActive = false;
      activeApSsid = "";
      activeApPass = "";
      Serial.println("[WIFI-AP] Kisisel Wi-Fi KAPATILDI.");
    }
  }
}

// =========================================================================
// HARİCİ AĞA BAĞLANMA (Yalnızca STANDALONE_TEST_MODE = false iken çalışır)
// =========================================================================
void connectToUpstreamWifi() {
  if (STANDALONE_TEST_MODE) return;

  WiFi.mode(WIFI_AP_STA);
  if (USE_EDUROAM) {
    Serial.println("[WIFI-STA] Eduroam agina baglaniliyor...");
    esp_wifi_sta_wpa2_ent_set_identity((uint8_t *)EAP_IDENTITY, strlen(EAP_IDENTITY));
    esp_wifi_sta_wpa2_ent_set_username((uint8_t *)EAP_USERNAME, strlen(EAP_USERNAME));
    esp_wifi_sta_wpa2_ent_set_password((uint8_t *)EAP_PASSWORD, strlen(EAP_PASSWORD));
    static esp_eap_ttls_phase2_types phase2 = ESP_EAP_TTLS_PHASE2_PAP;
    esp_wifi_sta_wpa2_ent_set_ttls_phase2_method(phase2);
    esp_wifi_sta_wpa2_ent_enable();
    WiFi.begin(EDUROAM_SSID);
  } else {
    Serial.printf("[WIFI-STA] Hotspot (%s) agina baglaniliyor...\n", HOTSPOT_SSID);
    WiFi.begin(HOTSPOT_SSID, HOTSPOT_PASS);
  }

  int retry = 0;
  while (WiFi.status() != WL_CONNECTED && retry < 30) {
    delay(500);
    Serial.print(".");
    retry++;
  }

  if (WiFi.status() == WL_CONNECTED) {
    Serial.print("\n[WIFI-STA] Baglandi! IP: ");
    Serial.println(WiFi.localIP());
  } else {
    Serial.println("\n[WIFI-STA] Baglanti kurulamadi, sonraki dongude tekrar denenecek.");
  }
}

// =========================================================================
// SENSÖR OKUMA FONKSİYONLARI
// =========================================================================
float readTemperatureC() {
  // ESP32 ADC gürültüsünü önlemek için 16 örneklik fabrika kalibreli mV okuması
  uint32_t totalMv = 0;
  for (int i = 0; i < 16; i++) {
    totalMv += analogReadMilliVolts(LM35_PIN);
    delayMicroseconds(200);
  }
  float avgMv = totalMv / 16.0;
  float tempC = avgMv / 10.0; // LM35: 10 mV = 1 °C
  return round(tempC * 10.0) / 10.0;
}

long readDistanceCm() {
  digitalWrite(TRIG_PIN, LOW);
  delayMicroseconds(2);
  digitalWrite(TRIG_PIN, HIGH);
  delayMicroseconds(10);
  digitalWrite(TRIG_PIN, LOW);

  long duration = pulseIn(ECHO_PIN, HIGH, 25000); // 25ms timeout (~4.2m)
  if (duration == 0) return 999; // Engel yok
  long cm = (duration * 0.0343) / 2;
  return (cm <= 0) ? 999 : cm;
}

// Yuvada sabit duran kartı kesintisiz algılayan fonksiyon
String pollRfidReader() {
  byte bufferATQA[2];
  byte bufferSize = sizeof(bufferATQA);
  MFRC522::StatusCode status = rfid.PICC_WakeupA(bufferATQA, &bufferSize);

  if (status == MFRC522::STATUS_OK || status == MFRC522::STATUS_COLLISION) {
    if (rfid.PICC_ReadCardSerial()) {
      String uid = "";
      for (byte i = 0; i < rfid.uid.size; i++) {
        if (rfid.uid.uidByte[i] < 0x10) uid += "0";
        uid += String(rfid.uid.uidByte[i], HEX);
      }
      uid.toUpperCase();
      rfid.PICC_HaltA();
      rfid.PCD_StopCrypto1();
      return uid;
    }
  }
  return "";
}

void updateCardState() {
  // Kilit fiziksel olarak kapalıyken kart içeride hapistir, durumu koru
  if (isBreakLocked && currentCardUid != "") return;

  String detectedUid = pollRfidReader();

  if (detectedUid != "") {
    cardMissCounter = 0;
    if (currentCardUid != detectedUid) {
      currentCardUid = detectedUid;
      Serial.printf("\n[RFID] Kart Yerlestirildi -> UID: %s\n", currentCardUid.c_str());

      // Standalone test modunda kart takıldığı an erişim ve kişisel Wi-Fi otomatik açılır
      if (STANDALONE_TEST_MODE) {
        accessGranted = true;
        String testSsid = String(DESK_ID) + "-" + currentCardUid;
        updatePersonalWifi(true, testSsid, "12345678");
      }
    }
  } else {
    if (currentCardUid != "") {
      cardMissCounter++;
      if (cardMissCounter >= CARD_MISS_LIMIT) {
        Serial.printf("\n[RFID] Kart Cikarildi -> Eski UID: %s\n", currentCardUid.c_str());
        currentCardUid  = "";
        cardMissCounter = 0;
        accessGranted   = false;
        setServoLock(false);
        updatePersonalWifi(false, "", "");
      }
    }
  }
}

// =========================================================================
// TELEMETRİ RAPORLAMA VE SUNUCU İLETİŞİMİ
// =========================================================================
void processTelemetryAndSync() {
  long distanceCm   = readDistanceCm();
  bool motion       = (digitalRead(PIR_PIN) == HIGH);
  float temperature = readTemperatureC();

  // Doluluk Kararı: Geçerli kart takılıysa VEYA (bacak mesafesi < 45cm ve üstte hareket varsa)
  bool legDetected = (distanceCm < LEG_DISTANCE_CM);
  bool isOccupied  = (currentCardUid != "") || (legDetected && motion);

  StaticJsonDocument<512> doc;
  doc["deskId"]      = DESK_ID;
  doc["deskName"]    = DESK_NAME;
  doc["isOccupied"]  = isOccupied;
  doc["isBreak"]     = isBreakLocked;
  if (currentCardUid == "") {
    doc["cardUid"] = nullptr;
  } else {
    doc["cardUid"] = currentCardUid;
  }
  doc["temperature"] = temperature;
  doc["distanceCm"]  = distanceCm;
  doc["motion"]      = motion;

  String payload;
  serializeJson(doc, payload);

  // Durum özetini Seri Port'a yazdır
  Serial.printf("[DURUM] %s | Kart: %s | Mola: %s | AltMesafe: %ld cm | PIR: %s | Sicaklik: %.1f C | WiFi-AP: %s\n",
                isOccupied ? "DOLU" : "BOS ",
                currentCardUid == "" ? "YOK" : currentCardUid.c_str(),
                isBreakLocked ? "EVET" : "HAYIR",
                distanceCm,
                motion ? "HAREKET VAR" : "YOK",
                temperature,
                softApActive ? activeApSsid.c_str() : "KAPALI");

  // Eğer sunucu modundaysak C# Backend'e HTTP POST at ve yanıtı işle
  if (!STANDALONE_TEST_MODE) {
    if (WiFi.status() != WL_CONNECTED) {
      connectToUpstreamWifi();
      return;
    }

    HTTPClient http;
    http.begin(SERVER_URL);
    http.setTimeout(2000); // Sunucu yanıt vermezse döngüyü uzun süre kilitleme
    http.addHeader("Content-Type", "application/json");
    int httpCode = http.POST(payload);

    if (httpCode == 200) {
      String response = http.getString();
      StaticJsonDocument<384> resDoc;
      DeserializationError err = deserializeJson(resDoc, response);

      if (!err) {
        accessGranted = resDoc["accessGranted"] | false;

        // Sunucu kilit komutu gönderdiyse uygula.
        // DİKKAT: Backend komut yokken "lockCommand": null gönderir. null'u false sanıp
        // kilidi açmamak için isNull() kontrolü şart (yoksa mola kilidi 2.5 sn'de bir açılır).
        if (!resDoc["lockCommand"].isNull()) {
          bool cmdLock = resDoc["lockCommand"];
          if (cmdLock && !(accessGranted && currentCardUid != "")) {
            setServoLock(false); // Yetkisiz/boş yuvada asla kilitleme
          } else {
            setServoLock(cmdLock);
          }
        }

        // Sunucudan gelen kişisel Wi-Fi ayarını uygula
        if (resDoc.containsKey("wifiConfig")) {
          bool apEnabled = resDoc["wifiConfig"]["enabled"] | false;
          String defaultSsid = String(DESK_ID) + "-OZEL";
          String apSsid      = resDoc["wifiConfig"]["ssid"] | defaultSsid;
          String apPass      = resDoc["wifiConfig"]["password"] | "12345678";
          updatePersonalWifi(apEnabled && accessGranted && currentCardUid != "", apSsid, apPass);
        }
      } else {
        Serial.printf("[HTTP] JSON hatasi: %s\n", err.c_str());
      }
    } else if (httpCode > 0) {
      Serial.printf("[HTTP HATA] Sunucu %d dondu: %s\n", httpCode, http.getString().c_str());
    } else {
      Serial.printf("[HTTP HATA] Sunucuya ulasilamadi (%s). IP/port/firewall kontrol edin.\n",
                    http.errorToString(httpCode).c_str());
    }
    http.end();
  }
}

// =========================================================================
// KURULUM (SETUP)
// =========================================================================
void setup() {
  Serial.begin(115200);
  delay(800);

  Serial.println("\n==========================================");
  Serial.printf(" AKILLI CALISMA MASASI BASLATILIYOR (%s)\n", DESK_ID);
  Serial.printf(" Mod: %s\n", STANDALONE_TEST_MODE ? "SUNUCUSUZ TEK BASINA TEST" : "C# BACKEND BAGLANTILI");
  Serial.println(" Seri Port Komutlari: [b] Mola Kilidi Ac/Kapat | [s] JSON Yazdir");
  Serial.println("==========================================\n");

  pinMode(TRIG_PIN, OUTPUT);
  pinMode(ECHO_PIN, INPUT);
  pinMode(PIR_PIN, INPUT);
  pinMode(BTN_BREAK_PIN, INPUT_PULLUP);

  SPI.begin();
  rfid.PCD_Init();
  delay(50);

  // RC522 donanım bağlantı kontrolü
  byte version = rfid.PCD_ReadRegister(rfid.VersionReg);
  if (version == 0x00 || version == 0xFF) {
    Serial.println("[UYARI] RC522 RFID modulu algilanamadi! SPI ve 3.3V kablolarini kontrol edin.");
  } else {
    Serial.printf("[OK] RC522 RFID Modulu Hazir (Firmware: 0x%02X)\n", version);
  }

  lockServo.attach(SERVO_PIN);
  setServoLock(false); // Başlangıçta kilit açık

  WiFi.mode(WIFI_AP_STA);
  if (!STANDALONE_TEST_MODE) {
    connectToUpstreamWifi();
  }
}

// =========================================================================
// ANA DÖNGÜ (LOOP)
// =========================================================================
void loop() {
  unsigned long now = millis();

  // 1. RFID Kart Kontrolü (Her 200 ms)
  if (now - lastRfidCheckTime >= RFID_INTERVAL) {
    updateCardState();
    lastRfidCheckTime = now;
  }

  // 2. Fiziksel Mola Butonu Kontrolü (Kart takılı ve onaylıysa kilit aç/kapat)
  if (digitalRead(BTN_BREAK_PIN) == LOW && (now - lastButtonTime > 500)) {
    lastButtonTime = now;
    if (currentCardUid != "" && accessGranted) {
      setServoLock(!isBreakLocked);
    } else {
      Serial.println("[UYARI] Mola kilidi icin once gecerli bir kart yerlestirin.");
    }
  }

  // 3. Seri Port Üzerinden Manuel Test Komutları ('b' veya 's')
  if (Serial.available() > 0) {
    char cmd = Serial.read();
    if (cmd == 'b' || cmd == 'B') {
      if (currentCardUid != "" && accessGranted) {
        setServoLock(!isBreakLocked);
      } else {
        Serial.println("[TEST] Mola kilidini test etmek icin once RC522 uzerine kart koyun.");
      }
    } else if (cmd == 's' || cmd == 'S') {
      processTelemetryAndSync();
    }
  }

  // 4. Periyodik Sensör Okuma ve Telemetri Gönderimi (Her 2.5 sn)
  if (now - lastTelemetryTime >= TELEMETRY_INTERVAL) {
    processTelemetryAndSync();
    lastTelemetryTime = now;
  }
}
