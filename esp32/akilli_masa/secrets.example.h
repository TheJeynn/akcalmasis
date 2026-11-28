// Bu dosyayı "secrets.h" adıyla kopyalayıp kendi bilgilerinizi girin.
// secrets.h .gitignore'dadır, GitHub'a gönderilmez.
#pragma once

// C# backend'in çalıştığı bilgisayarın IP'si (ipconfig -> Wi-Fi IPv4)
#define SERVER_URL_VALUE "http://192.168.43.25:5000/api/desks/telemetry"

// Telefon hotspot bilgileri
#define HOTSPOT_SSID_VALUE "TELEFON_HOTSPOT_ADI"
#define HOTSPOT_PASS_VALUE "HOTSPOT_SIFRESI"

// Eduroam (USE_EDUROAM true ise)
#define EAP_IDENTITY "ogrenci_no"
#define EAP_USERNAME "ogrenci_no"
#define EAP_PASSWORD "eduroam_sifresi"
