# PatiTakip - Veteriner Kliniği Randevu ve Hasta Takip Sistemi

**Öğrenci Numarası:** B241200027
**Ad Soyad:** Semiramis Demirezen
**Ders Grubu:** A Grubu
**GitHub:** https://github.com/semiramis-demirezen/PatiTakip

---

## 1. Projenin amacı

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
| **Veteriner** | Yalnızca kendisine atanan randevuları görür. Randevuları onaylar, reddeder veya tamamlar. Tamamlanan randevuya muayene notu girer ve randevusu olduğu hayvanların aşı kayıtlarını yönetir |
| **Üye (hayvan sahibi)** | Kayıt olur, birden fazla evcil hayvan ekler/düzenler, hekim ve hizmet seçerek randevu alır, hayvanlarının aşı takvimini ve muayene notlarını görür |

### Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10), C#
- Entity Framework Core (Code First, Migration), LINQ, SQLite
- ASP.NET Core Identity (rol bazlı yetkilendirme) ve Bearer token (API / MCP)
- ModelContextProtocol.AspNetCore (resmî MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery (jQuery Validation ile istemci tarafı doğrulama)

### Mimari

Randevu kuralları servis katmanında uygulanır. MVC sayfaları, REST API ve MCP araçları aynı servisleri kullanır.

| Servis | Görevi |
|---|---|
| `AppointmentService` | Müsait saat hesabı, mesai ve çakışma kontrolü (hizmet süresi dahil), randevu oluşturma/güncelleme, durum geçişleri |
| `VaccinationService` | Bir evcil hayvanın geçmiş ve yaklaşan aşıları |
| `ReportService` | Hizmet türüne göre randevu sayısı ve ciro |
| `AccessService` | Kullanıcının hangi hayvan ve randevuları görebileceği (yetkilendirme) |

### Yetkilendirme (Authorization)

- Yönetim ekranlarında rol kontrolü uygulanır. Klinik liste ve detay API uçları herkese açıktır.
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
- `PetOwner.UserId` ve `Veterinarian.UserId` alanları Identity kullanıcılarıyla uygulama düzeyinde eşleştirilir. Bu alanlarda açık foreign key tanımı bulunmaz.
- `Clinic` bağımsız bir tanımlama tablosudur. Bu sürümde klinik mesai kontrolü tek klinik senaryosuna göre uygulanmıştır.

---

## 3. Ekran Görüntüleri


### Genel Bakış
![Genel Bakış](docs/screenshots/genel-bakis.png)

### Admin Paneli
![Admin Paneli](docs/screenshots/admin.png)

### Üye Paneli
![Üye Paneli](docs/screenshots/uye.png)

### Veteriner Paneli
![Veteriner Paneli](docs/screenshots/veteriner.png)


## 4. REST API

API, entity yerine **DTO** döndürür ve doğru HTTP durum kodlarını kullanır (`200`, `201`, `400`, `401`, `403`, `404`). Filtreleme işlemleri **LINQ** sorgularıyla yapılır. Üye ekranındaki "uygun saatleri gör" paneli bu API'yi jQuery ile çağırır.

### Kimlik doğrulama

API uçları hem oturum çerezini (tarayıcı) hem de Bearer token'ı kabul eder. Token almak için:

```http
POST /api/auth/token
Content-Type: application/json

{ "email": "[ADMIN_EMAIL]", "password": "[SUNUM_SIFRESI]" }
```

Cevapta `accessToken` döner. Sonraki isteklerde `Authorization: Bearer <access_token>` başlığı gönderilir.

### Uç noktalar

| Metot | Adres | Açıklama | Yetki | Kodlar |
|---|---|---|---|---|
| POST | `/api/auth/token` | Token üretir | Herkes | 200, 400, 401 |
| GET | `/api/veterinarians?specialty=` | Tüm veteriner hekimler (uzmanlığa göre filtre) | Giriş yapmış | 200 |
| GET | `/api/veterinarians/{id}` | Tek veteriner | Giriş yapmış | 200, 404 |
| GET | `/api/veterinarians/available?serviceId=&date=` | Belirli tarihte, seçilen hizmet için uygun hekim ve saatler | Giriş yapmış | 200, 400, 404 |
| GET | `/api/clinics` | Klinik listesi | Herkes | 200 |
| GET | `/api/clinics/{id}` | Klinik detayı | Herkes | 200, 404 |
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
    "veterinarianName": "Dr. Semiramis Demirezen",
    "specialty": "Küçük Hayvan",
    "date": "2026-12-07",
    "times": ["09:00", "09:15", "09:30", "09:45", "10:00"]
  },
  {
    "veterinarianId": 2,
    "veterinarianName": "Dr. Vahide Erdoğan",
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

## 5. Yapay zekâ asistanlarıyla entegrasyon (MCP)

Bir kullanıcı “Pamuk’un bir sonraki aşısı ne zaman?” diye sorduğunda MCP destekli bir asistan, `asi_takvimi` aracına hayvanın adını gönderebilir. PatiTakip kullanıcının erişebildiği kayıtları sorgular ve kayıtlı doz tarihini döndürür. Tarih veritabanındaki aşı kaydından gelir.

Asistan aynı bağlantı üzerinden hizmetleri, uygun saatleri ve randevuları sorgulayabilir. Üye adına randevu oluşturulduğunda sistem önce hekimin çalışma saatlerini ve mevcut randevularını kontrol eder. Uygun talepler “Bekliyor” durumunda kaydedilir. Onay kararını veteriner veya yönetici verir.

Uygulama, `ModelContextProtocol.AspNetCore` paketiyle bir MCP sunucusu içerir. Adres: **`/mcp`** (Streamable HTTP).

- Uç **yetkilendirme ile korunur**: geçerli bir Bearer token gerekir.
- Araçlar token'daki kullanıcıya göre çalışır. **yalnızca ilgili kullanıcının verisini** döndürür (üye yalnızca kendi hayvanlarını ve randevularını görür).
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
   curl -X POST http://localhost:5042/api/auth/token -H "Content-Type: application/json" -d '{"email":"uye@gmail.com","password":"<demo-parolası>"}'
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

### MCP araç listesi

Aşağıdaki ekran görüntülerinde MCP sunucusunun sunduğu beş araç gösterilmektedir.

![MCP Araçları - 1](docs/screenshots/mcp-tools1.png)

![MCP Araçları - 2](docs/screenshots/mcp-tools2.png)

---


### MCP istemcisinden yaptığım çağrılar

MCP Inspector üzerinden üye hesabıyla iki aracı çağırdım. `asi_takvimi` Pamuk’un bir sonraki karma aşı tarihini 07.06.2027 olarak döndürdü. `randevularim` çıktısında Pamuk’un muayenesi onaylanmış, Karabaş’ın aşı randevusu ise beklemedeydi.

![MCP Inspector ile Pamuk’un aşı takvimi ve üyenin randevuları](docs/screenshots/mcp-cagrilari.png)

Bu testte MCP araçlarını doğrudan çağırdım. Uygulamanın içinde çalışan bir dil modeli bulunmuyor.

## 6. Yerel demo kurulumu

.NET 10 SDK ve dotnet-ef 10 gerekir. Ubuntu'da proje dizininde çalıştırın. Araç kurulu değilse önce `dotnet tool install --global dotnet-ef --version "10.*"` komutunu kullanın.

```bash
export PATH="$PATH:$HOME/.dotnet/tools"
export ASPNETCORE_ENVIRONMENT=Development
export ConnectionStrings__DefaultConnection="Data Source=$PWD/patitakip-demo.db"
export PatiTakip__SeedDemoData=true
export SeedAdmin__Email="B241200027@sakarya.edu.tr"
read -rsp "Ödevde belirtilen yönetici parolası: " SeedAdmin__Password
echo
read -rsp "Dört demo hesabı için yerel parola (en az 6 karakter): " DemoAccounts__Password
echo
export SeedAdmin__Password DemoAccounts__Password
dotnet restore && dotnet ef database update --connection "$ConnectionStrings__DefaultConnection" && dotnet run --launch-profile http
```

Tarayıcıda http://localhost:5042 adresini açın. Sadece yerel test için boş bir demo veritabanı kullanın. Mevcut hesapların parolaları yeniden başlatmada değişmez. Dört demo hesabından yalnızca bir kısmı varsa kalanlar otomatik oluşturulmaz.

| Hesap | Rol | Örnek kayıt |
|---|---|---|
| veteriner@gmail.com | Veteriner | Dr. Semiramis Demirezen |
| veteriner2@gmail.com | Veteriner | Dr. Vahide Erdoğan |
| uye@gmail.com | Üye | Nurbaki Demirezen, Pamuk ve Karabaş |
| uye2@gmail.com | Üye | Nurullah Demirezen, Fındık, Köpük ve Minnoş |

Yeni bir terminalde aynı kayıtları açmak için proje dizininde şu komutu kullanın.

```bash
ConnectionStrings__DefaultConnection="Data Source=$PWD/patitakip-demo.db" dotnet run --launch-profile http
```

Yerel veritabanını, parolaları ve erişim belirteçlerini Git'e eklemeyin. MCP örneğindeki parola yer tutucusunu yerel demo parolasıyla değiştirin. Müsaitlik sorgusunda gelecekteki bir iş gününü seçin.

## 7. Geliştirme ve kontrol

Önce modelleri ve veritabanını, ardından yönetim ekranlarını ve randevu kurallarını geliştirdim. Üye ve veteriner panellerinde kullanıcıya göre filtreleme ekledim. REST ve MCP üzerinden aynı randevu servisine erişilebiliyor.

İki üye hesabıyla ayrı ayrı oturum açarak hayvan listelerini karşılaştırın. Diğer üyeye ait bir kaydın adresini açmayı deneyin. İkinci veterinerin randevularına ilk veteriner hesabıyla işlem yapılamadığını kontrol edin. Aynı hekime çakışan iki randevu talebi göndererek ikinci talebin reddedildiğini doğrulayın.

## 8. Yapay Zekâ Kullanımı

Bazı kodları hazırlarken ve düzenlerken, hataları çözerken, MCP çağrılarını test ederken ve bu raporu düzenlerken ChatGPT’den destek aldım. Değişiklikleri VS Code’da uyguladım ve farklı kullanıcı rolleriyle test ettim.
