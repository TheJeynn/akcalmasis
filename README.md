# AKÇALMASİS – Akıllı Çalışma Masası Sistemi

ESP32 tabanlı akıllı çalışma masaları ile ASP.NET Core backend'inden oluşan rezervasyon ve doluluk takip sistemi. Öğrenci kartını (RFID) masaya okutur, sistem rezervasyonu doğrular, masaya özel Wi-Fi erişimi açar ve mola sırasında servo kilitle masayı korur.

## Özellikler

- **RFID ile erişim** – Kart UID'si rezervasyon sahibiyle eşleşirse erişim verilir; rezervasyonu olmayan kayıtlı kullanıcılar boş masayı doğrudan kullanabilir (walk-in).
- **Doluluk algılama** – Mesafe sensörü ve PIR ile masada biri olup olmadığı tespit edilir.
- **Masaya özel Wi-Fi** – Erişim verildiğinde ESP32, `MASA-01-AD` formatında bir SSID yayınlar.
- **Mola kilidi** – Mola sırasında servo kilit devreye girer; yetkisiz kartla asla kilitlenmez.
- **Rezervasyon yönetimi** – Çakışma kontrolü; 15 dakika içinde kart okutulmayan rezervasyon otomatik iptal edilir, süresi dolan oturumlar otomatik tamamlanır.
- **Telemetri kaydı** – Sıcaklık ve doluluk her 30 saniyede veya durum değiştiğinde loglanır.
- **Canlı dashboard** – `wwwroot/index.html` üzerinden masa durumları, rezervasyonlar ve kilit kontrolü.

## Mimari

```mermaid
flowchart LR
    subgraph Masa[ESP32 Masa Ünitesi]
        RFID[RFID Okuyucu]
        SENS[Mesafe + PIR + Sıcaklık]
        SERVO[Servo Kilit]
        AP[Wi-Fi Yayını]
    end
    Masa -- "POST /api/desks/telemetry" --> API[ASP.NET Core API]
    API -- "accessGranted, lockCommand, wifiConfig" --> Masa
    API <--> DB[(SQLite)]
    BG[DeskBackgroundService] --> DB
    UI[Web Dashboard] <--> API
```

## Masa Durumları

| Durum | Anlamı |
|---|---|
| `AVAILABLE` | Masa boş ve rezervasyonsuz |
| `RESERVED` | Yaklaşan/başlamış rezervasyon var, kart henüz okutulmadı |
| `OCCUPIED` | Masada biri var |
| `BREAK` | Yetkili kullanıcı molada, kilit aktif |

## Kurulum

Gereksinimler: [.NET 10 SDK](https://dotnet.microsoft.com/download)

```bash
git clone https://github.com/TheJeynn/akcalmasis.git
cd akcalmasis
dotnet run
```

Uygulama açılışta migration'ları otomatik uygular ve `smartdesk.db` dosyasını oluşturur. Dashboard: http://localhost:5142

Örnek veriler (`Data/AppDbContext.cs`): 2 kullanıcı ve `MASA-01`, `MASA-02` masaları. Kendi kart UID'lerinizi buradan güncelleyip yeni migration oluşturun:

```bash
dotnet ef migrations add SeedGuncelleme
```

### ESP32

ESP32'nin sunucuya ulaşabilmesi için uygulamayı yerel ağda dinletin ve firmware'deki sunucu adresini bilgisayarınızın IP'siyle güncelleyin:

```bash
dotnet run --urls http://0.0.0.0:5142
```

## API

| Metot | Endpoint | Açıklama |
|---|---|---|
| `POST` | `/api/desks/telemetry` | ESP32 sensör verisini gönderir, erişim/kilit/Wi-Fi yanıtı alır |
| `GET` | `/api/desks` | Tüm masaların anlık durumu |
| `POST` | `/api/desks/{deskId}/lock` | Mola kilidini aç/kapat |
| `GET` | `/api/desks/{deskId}/logs` | Son 50 telemetri kaydı |
| `GET` | `/api/reservations` | Son 30 rezervasyon |
| `POST` | `/api/reservations` | Yeni rezervasyon |

**Telemetri isteği (ESP32 → sunucu):**

```json
{
  "deskId": "MASA-01",
  "deskName": "Çalışma Masası 1",
  "isOccupied": true,
  "isBreak": false,
  "cardUid": "A3F9120B",
  "temperature": 23.5,
  "distanceCm": 42,
  "motion": true
}
```

**Yanıt:**

```json
{
  "ok": true,
  "accessGranted": true,
  "lockCommand": false,
  "reservedBy": "Burak Kahveci",
  "wifiConfig": { "enabled": true, "ssid": "MASA-01-BURAK", "password": "masa2026" }
}
```

**Rezervasyon isteği:**

```json
{
  "deskId": "MASA-01",
  "studentNumber": "b241210374",
  "startTime": "2026-12-07T10:00:00",
  "endTime": "2026-12-07T12:00:00"
}
```

## Proje Yapısı

```
├── Program.cs                     # API endpoint'leri
├── Models/                        # Desk, User, Reservation, TelemetryLog
├── Dtos/                          # İstek/yanıt kayıtları
├── Data/AppDbContext.cs           # EF Core context + örnek veriler
├── Services/DeskBackgroundService.cs  # Rezervasyon zaman aşımı ve durum güncellemeleri
├── Migrations/
└── wwwroot/index.html             # Dashboard
```

## Yol Haritası

- [ ] ESP32 firmware'inin repoya eklenmesi (`/firmware`)
- [ ] Cihaz başına API anahtarı ile telemetri doğrulaması
- [ ] Wi-Fi şifresinin `/api/desks` yanıtından çıkarılması, rezervasyon başına rastgele şifre
- [ ] Kart çekildiğinde oturumu hemen bitirmek yerine tolerans süresi
- [ ] Mola süre sınırı, OLED ekran ve durum LED'i
- [ ] SignalR ile canlı dashboard, MQTT desteği
- [ ] Doluluk istatistikleri ve admin paneli
