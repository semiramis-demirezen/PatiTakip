# PatiTakip - Veteriner Kliniği Randevu ve Hasta Takip Sistemi

**Öğrenci Numarası:** B241200027  
**Ad Soyad:** Semiramis Demirezen  
**Ders Grubu:** A Grubu  
**GitHub:** https://github.com/semiramis-demirezen/PatiTakip

---

## 1. Projeyi Tanıtma

PatiTakip, veteriner klinikleri için geliştirdiğim bir **randevu ve hasta takip sistemidir**. Web Programlama dersi (2026-2027 Güz) proje ödevi olarak ASP.NET Core MVC ile geliştirildi.

Sistem şunları yönetir:

- Klinikler, çalışma saatleri, sunulan hizmetler (süre ve ücret ile)
- Veteriner hekimler, uzmanlık alanları, verebildikleri hizmetler ve müsaitlik saatleri
- Hayvan sahipleri (üyeler), evcil hayvanları ve aşı kayıtları
- Randevular (onay mekanizması, çakışma ve mesai kontrolü) ve muayene notları
- REST API ve yapay zekâ asistanlarının çağırabileceği bir **MCP sunucusu**

### Roller

| Rol | Yapabildikleri |
|---|---|
| **Admin** | Tüm varlıklar için CRUD (klinik, hizmet, veteriner, hayvan sahibi, evcil hayvan, aşı, randevu, çalışma saati), randevu onay/ret, kullanıcı (veteriner/üye) hesabı oluşturma, muayene kayıtlarını görme, raporlar (REST API) |
| **Veteriner** | Yalnızca kendisine atanan randevuları görür; onaylar/reddeder/tamamlar, tamamlanan randevuya muayene notu girer, randevusu olduğu hayvanların aşı kayıtlarını yönetir |
| **Üye (hayvan sahibi)** | Kayıt olur, birden fazla evcil hayvan ekler/düzenler, hekim ve hizmet seçerek randevu alır, hayvanlarının aşı takvimini ve muayene notlarını görür |

### Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10), C#
- Entity Framework Core (Code First, Migration), LINQ, SQLite
- ASP.NET Core Identity (rol bazlı yetkilendirme) ve Bearer token (API / MCP)
- ModelContextProtocol.AspNetCore (resmî MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery (jQuery Validation ile istemci tarafı doğrulama)

### Mimari

Tüm iş kuralları **servis katmanında** (`Services/`) tek yerde yazılmıştır. MVC sayfaları, REST API ve MCP araçları aynı servisleri kullanır.

| Servis | Görevi |
|---|---|
| `AppointmentService` | Müsait saat hesabı, mesai ve çakışma kontrolü (hizmet süresi dahil), randevu oluşturma/güncelleme, durum geçişleri |
| `VaccinationService` | Bir evcil hayvanın geçmiş ve yaklaşan aşıları |
| `ReportService` | Hizmet türüne göre randevu sayısı ve ciro |
| `AccessService` | Kullanıcının hangi hayvan ve randevuları görebileceği (yetkilendirme) |

### Yetkilendirme (Authorization)

- Her controller `[Authorize(Roles = ...)]` ile korunur.
- Üye, adres çubuğunda `id` değiştirerek başka bir üyenin hayvanını veya randevusunu **göremez**: sorgular her zaman `AccessService` üzerinden kullanıcıya göre filtrelenir ve başkasına ait kayıt için `404` döner.
- Veteriner yalnızca kendisine atanan randevulara işlem yapabilir.

---

## 2. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    PetOwner ||--o{ Pet : "sahip"
    Pet ||--o{ Vaccination : "aşı kaydı"
    Pet ||--o{ Appointment : "randevu"
    Veterinarian ||--o{ Appointment : "randevu"
    Service ||--o{ Appointment : "hizmet"
    Veterinarian ||--o{ VeterinarianWorkingHour : "mesai"
    Veterinarian ||--o{ VeterinarianService : "verebildiği hizmet"
    Service ||--o{ VeterinarianService : "hekim eşleşmesi"
    Appointment ||--o| MedicalRecord : "muayene notu"

    Clinic {
        int Id PK
        string Name
        string Address
        string Phone
        string OpeningHours
    }
    PetOwner {
        int Id PK
        string FullName
        string Phone
        string Email
        string UserId
    }
    Pet {
        int Id PK
        string Name
        string Species
        string Breed
        date BirthDate
        double Weight
        int PetOwnerId FK
    }
    Vaccination {
        int Id PK
        int PetId FK
        string VaccineName
        date DateAdministered
        date NextDoseDate
    }
    Veterinarian {
        int Id PK
        string FullName
        string Specialty
        string UserId
    }
    VeterinarianWorkingHour {
        int Id PK
        int VeterinarianId FK
        int WeekDay
        time StartTime
        time EndTime
    }
    Service {
        int Id PK
        string Name
        int DurationMinutes
        decimal Price
    }
    VeterinarianService {
        int Id PK
        int VeterinarianId FK
        int ServiceId FK
    }
    Appointment {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        int ServiceId FK
        datetime AppointmentDate
        string Status
        string CreatedByName
    }
    MedicalRecord {
        int Id PK
        int AppointmentId FK
        string Notes
        datetime CreatedAt
    }
```

- Randevu durumları: `Bekliyor` → `Onaylandı` / `Reddedildi` → `Tamamlandı`
- Randevu detayları (hizmet, süre, ücret, hekim, hayvan, tarih/saat) `Appointment` ilişkileri üzerinden saklanır.
- Kimlik tabloları (`AspNetUsers`, `AspNetRoles`, ...) ASP.NET Core Identity tarafından oluşturulur.
- `PetOwner.UserId` ve `Veterinarian.UserId` alanları Identity kullanıcılarıyla uygulama düzeyinde eşleştirilir; bu alanlarda açık foreign key tanımı bulunmaz.
- `Clinic` bağımsız bir tanımlama tablosudur. Bu sürümde klinik mesai kontrolü tek klinik senaryosuna göre uygulanmıştır.

---

## 3. Ekran Görüntüleri

**Admin - Genel Bakış**

> Bu bölümdeki ekran görüntülerini Codespaces üzerinde test ederek `docs/screenshots/` klasörüne ekleyin. Önceden var olmayan görüntüler doğrulanmış çıktı olarak gösterilmez.

<!--
Ekran görüntülerini docs/screenshots/ klasörüne ekledikten sonra aşağıdaki satırların başındaki yorumu kaldırın:

**Giriş ve Üye Ol**
![Giriş](docs/screenshots/giris.png)
![Üye Ol](docs/screenshots/uye-ol.png)

**Admin - Randevular, Veterinerler, Hizmetler, Kullanıcı Yönetimi**
![Randevular](docs/screenshots/admin-randevular.png)
![Kullanıcı Yönetimi](docs/screenshots/admin-kullanicilar.png)

**Veteriner Paneli - Randevu onayı ve muayene notu**
![Veteriner Paneli](docs/screenshots/veteriner-paneli.png)

**Üye Paneli - Hayvanlarım, Randevu Al (uygun saatler), Sağlık Dosyası**
![Üye Paneli](docs/screenshots/uye-paneli.png)
![Randevu Al](docs/screenshots/uye-randevu-al.png)
-->

---

## 4. REST API

API, entity yerine **DTO** döndürür ve doğru HTTP durum kodlarını kullanır (`200`, `201`, `400`, `401`, `403`, `404`). Filtreleme işlemleri **LINQ** sorgularıyla yapılır. Üye ekranındaki "uygun saatleri gör" paneli bu API'yi jQuery ile çağırır.

### Kimlik doğrulama

API uçları hem oturum çerezini (tarayıcı) hem de Bearer token'ı kabul eder. Token almak için:

```http
POST /api/auth/token
Content-Type: application/json

{ "email": "[ADMIN_EMAIL]", "password": "[SUNUM_SIFRESI]" }
```

Cevapta `access_token` döner. Sonraki isteklerde `Authorization: Bearer <access_token>` başlığı gönderilir.

### Uç noktalar

| Metot | Adres | Açıklama | Yetki | Kodlar |
|---|---|---|---|---|
| POST | `/api/auth/token` | Token üretir | Herkes | 200, 400, 401 |
| GET | `/api/veterinarians?specialty=` | Tüm veteriner hekimler (uzmanlığa göre filtre) | Giriş yapmış | 200 |
| GET | `/api/veterinarians/{id}` | Tek veteriner | Giriş yapmış | 200, 404 |
| GET | `/api/veterinarians/available?serviceId=&date=` | Belirli tarihte, seçilen hizmet için uygun hekim ve saatler | Giriş yapmış | 200, 400, 404 |
| GET | `/api/services` | Hizmetler (süre, ücret) | Giriş yapmış | 200 |
| GET | `/api/pets` | Kullanıcının görebildiği evcil hayvanlar | Giriş yapmış | 200 |
| GET | `/api/pets/{id}/vaccinations` | Hayvanın aşı geçmişi ve yaklaşan aşıları | Hayvanın sahibi / veteriner / admin | 200, 404 |
| GET | `/api/appointments` | Kullanıcının randevuları | Giriş yapmış | 200 |
| GET | `/api/appointments/{id}` | Tek randevu (yalnızca kendi randevusu) | Giriş yapmış | 200, 404 |
| POST | `/api/appointments` | `Bekliyor` durumunda randevu oluşturur | Üye | 201, 400, 404 |
| GET | `/api/reports/services?from=&to=` | Hizmet türüne göre randevu sayısı ve ciro | Admin | 200, 400, 403 |

### Örnek istek / cevap

```http
GET /api/veterinarians/available?serviceId=1&date=2026-12-07
Authorization: Bearer <access_token>
```

```json
[
  {
    "veterinarianId": 1,
    "veterinarianName": "Dr. Elif Kaya",
    "specialty": "Küçük Hayvan",
    "date": "2026-12-07",
    "times": ["09:00", "09:15", "09:30", "09:45", "10:00"]
  },
  {
    "veterinarianId": 2,
    "veterinarianName": "Dr. Mert Aydın",
    "specialty": "Cerrahi",
    "date": "2026-12-07",
    "times": ["09:00", "09:15", "09:30"]
  }
]
```

(Bu JSON temsili bir örnektir, gerçek test çıktısı değildir. Dönen saatler hekimin mesaisine, hizmet süresine ve mevcut randevulara göre hesaplanır.)

Örnek rapor çağrısı: `GET /api/reports/services?from=2026-12-01&to=2026-12-31`

```json
{
  "from": "2026-12-01T00:00:00",
  "to": "2026-12-31T23:59:59.9999999",
  "items": [
    { "serviceId": 1, "serviceName": "Muayene", "appointmentCount": 4, "revenue": 1500 }
  ],
  "totalAppointments": 4,
  "totalRevenue": 1500
}
```

---

### REST API Testi

![REST API JSON Yanıtı](docs/screenshots/rest-api.png)

## 5. MCP (Model Context Protocol) Sunucusu

Uygulama, `ModelContextProtocol.AspNetCore` paketiyle bir MCP sunucusu içerir. Adres: **`/mcp`** (Streamable HTTP).

- Uç **yetkilendirme ile korunur**: geçerli bir Bearer token gerekir.
- Araçlar token'daki kullanıcıya göre çalışır; **yalnızca ilgili kullanıcının verisini** döndürür (üye yalnızca kendi hayvanlarını ve randevularını görür).
- Araçlar MVC sayfaları ve REST API ile **aynı servis katmanını** kullanır.

### Araçlar

| Araç | Açıklama | Veri yazar mı? |
|---|---|---|
| `hizmetleri_listele` | Hizmetleri numarası, süresi ve ücretiyle listeler | Hayır |
| `uygun_saatler(hizmetId, tarih)` | O gün boş olan hekim ve saatleri listeler | Hayır |
| `asi_takvimi(hayvanAdi)` | Evcil hayvanın geçmiş ve yaklaşan aşılarını döner (yalnızca kendi hayvanı) | Hayır |
| `randevu_olustur(hayvanAdi, hizmetId, veterinerId, tarihSaat)` | `Bekliyor` durumunda randevu oluşturur, çakışma varsa nedenini açıklar | **Evet** |
| `randevularim` | Kullanıcının görebildiği randevuları listeler | Hayır |

### MCP Inspector ile test

1. Uygulamayı çalıştırın: `dotnet run --launch-profile http`
2. Token alın (örnek üye hesabıyla):

   ```bash
   curl -X POST http://localhost:5042/api/auth/token -H "Content-Type: application/json" -d '{"email":"uye@ornek.com","password":"sifre123"}'
   ```
3. Inspector'ı başlatın: `npx @modelcontextprotocol/inspector`
4. Transport: **Streamable HTTP**, URL: `http://localhost:5042/mcp`
5. Authentication / Custom Headers bölümüne `Authorization: Bearer <access_token>` ekleyip bağlanın, **Tools** sekmesinden araçları çalıştırın.

VS Code için örnek `.vscode/mcp.json`:

```json
{
  "servers": {
    "patitakip": {
      "type": "http",
      "url": "http://localhost:5042/mcp",
      "headers": { "Authorization": "Bearer <access_token>" }
    }
  }
}
```

### MCP Inspector – Araç Listesi

Aşağıdaki ekran görüntülerinde MCP sunucusunun sunduğu beş araç gösterilmektedir.

![MCP Araçları - 1](docs/screenshots/mcp-tools1.png)

![MCP Araçları - 2](docs/screenshots/mcp-tools2.png)

---

## 6. Kurulum ve Çalıştırma

Gereksinimler: **.NET 10 SDK**, `dotnet-ef` aracı (`dotnet tool install --global dotnet-ef`).

```bash
dotnet restore
dotnet ef database update
dotnet run --launch-profile http
```

Uygulama `http://localhost:5042` adresinde açılır. Hazır betikler: `scripts/setup.ps1` (Windows) ve `scripts/setup.sh`.

Uygulama başlangıçta rol ve örnek veri hazırlama işlemlerini yapar. Admin hesabının oluşturulması için `SeedAdmin__Email` ve `SeedAdmin__Password` ortam değişkenlerinin ayarlanması gerekir.

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | `SeedAdmin__Email` ile ayarlanır | `SeedAdmin__Password` ile ayarlanır |

- Veteriner hesabı: Admin → **Kullanıcı Yönetimi** → *Kullanıcı Ekle* (rol: Veteriner, hekim seçilir).
- Üye hesabı: **Üye Ol** sayfasından kayıt olunur.
- Veritabanı SQLite (`patitakip.db`) dosyasıdır; bağlantı dizesinde parola yoktur. Yerel dosyalar (`*.db`, `appsettings.Development.json`) `.gitignore` ile depo dışında tutulur.

---

## 7. Geliştirme Süreci

Proje; modeller → veritabanı ve migration → CRUD ekranları → randevu kuralları (çalışma saati ve çakışma kontrolü) → Identity ve roller → servis katmanı → REST API → MCP sunucusu sırasıyla, düzenli commit'lerle geliştirildi.


---

---

## 8. Test ve Teslim Durumu

### Doğrulanan işlemler

- ASP.NET Core projesi başarıyla derlendi.
- Admin, Veteriner ve Üye ekranları tarayıcıda test edildi.
- Randevu oluşturma, onaylama, reddetme ve tamamlama işlemleri denendi.
- Randevu saati çakışması kontrol edildi.
- Veteriner çalışma saatleri için hatalı saat aralıkları engellendi.
- Aşı kayıtları ve muayene notlarının üye panelinde görüntülenmesi test edildi.
- REST API için yetkili ve yetkisiz istekler denendi.
- MCP Inspector ile beş araç çağrıldı.
- MCP üzerinden randevu oluşturma ve çakışma engelleme test edildi.
- Farklı kullanıcıya ait hayvan bilgisine erişim engellendi.
- Yönetim tablolarının mobil kart görünümü test edildi.

### Teslim öncesi yapılacaklar

- Gerçek ekran görüntülerini `docs/screenshots/` klasörüne eklemek.
- REST API ve MCP Inspector test kanıtlarını eklemek.
- Kurulum açıklamalarını temiz bir veritabanında doğrulamak.
- Deneme sürümünü GitHub deposuna güvenli şekilde aktarmak.
- Ödevin teslim dosyalarını ve commit geçmişini kontrol etmek.

### Güvenlik notu

Admin hesabı bilgileri kaynak kodda tutulmamalıdır.
`SeedAdmin__Email` ve `SeedAdmin__Password` ortam değişkenleri
kullanılmalıdır. Demo şifreleri gerçek ortamlarda kullanılmamalıdır.

## 9. Uygulama Ekran Görüntüleri

### Genel Bakış
![Genel Bakış](docs/screenshots/genel-bakis.png)

### Admin Paneli
![Admin Paneli](docs/screenshots/admin.png)

### Üye Paneli
![Üye Paneli](docs/screenshots/uye.png)

### Veteriner Paneli
![Veteriner Paneli](docs/screenshots/veteriner.png)
