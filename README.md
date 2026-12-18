# Veteriner Kliniği Randevu ve Hasta Takip Sistemi (Gültaşlar Veteriner Kliniği)

- **Öğrenci Numarası:** b241210010
- **Adı Soyadı:** Mirsad Gültaş
- **Ders Grubu:** 1/A
- **GitHub Bağlantısı:** https://github.com/MssraidGault/VetClinic-Appointment-System

---

## 1. Proje Hakkında ve Özellikler

Bu proje, **2026–2027 Güz Dönemi Web Programlama** dersi kapsamında **ASP.NET Core MVC (.NET 10 LTS)** kullanılarak geliştirilen **Gültaşlar Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.

Sistem; Serdivan / Sakarya merkezli tek klinik modeli (`Gültaşlar Veteriner Kliniği`) etrafında sunulan 9 veterinerlik hizmetini, 3 uzman veteriner hekimin yetkinlik ve çalışma saatlerini, hayvan sahiplerinin çoklu evcil hayvan (fotoğraf yükleme dahil) ve aşı kayıtlarını, hizmet süresi bazlı çakışma kontrollü randevu süreçlerini, LINQ tabanlı REST API raporlamasını ve bu iş kurallarını yapay zekâ asistanlarına açan yetkilendirmeli bir **MCP (Model Context Protocol)** sunucusunu tek uygulama içinde birleştirir.

### Kullanılan Teknolojiler
- **Backend & Framework:** ASP.NET Core MVC (.NET 10 LTS), C#
- **Veritabanı & ORM:** Entity Framework Core 10 (Code First, Migration), LINQ, SQLite (`vetclinic.db`)
- **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity (Rol tabanlı yetkilendirme + `AspNetUserTokens` tabanlı kişisel MCP/API token)
- **Yapay Zekâ Entegrasyonu:** `ModelContextProtocol.AspNetCore` v2.5.0 (Streamable HTTP MCP Sunucusu)
- **Frontend:** Bootstrap 5, HTML5, CSS3 (özgün kurumsal çam yeşili / krem tema ve `Plus Jakarta Sans`), JavaScript (`fetch` API), jQuery Unobtrusive Validation

### Mimari Özet ve Ortak Servis Katmanı
Proje, gereksiz soyutlama katmanları eklenmeden tek bir `VetClinicSystem` ASP.NET Core MVC projesi içinde okunabilir ve sürdürülebilir katmanlı yapıda tasarlanmıştır:

- `Models/Entities`: EF Core Code First veri modelleri ve Türkçe `DataAnnotations` doğrulama kuralları.
- `Models/DTOs` & `Models/ViewModels`: REST API ve MCP cevapları için yalnızca DTO'lar; MVC formları için ViewModel'ler (entity nesneleri API'den doğrudan döndürülmez).
- `Data`: `ApplicationDbContext` (Fluent API ilişkileri, hassasiyet ve silme davranışları) ve idempotent `DbSeeder`.
- `Services`: Tüm temel iş kurallarını barındıran **Ortak Servis Katmanı**:
  - `AppointmentService`: Hizmet süresi (`DurationMinutes`) dahil çakışma kontrolü, veteriner müsaitlik aralığı doğrulaması, 30 dakikalık slot üretimi, onay/red/tamamlama/iptal/güncelleme/silme akışları.
  - `VaccinationService`: Sahiplik (IDOR) korumalı geçmiş ve yaklaşan aşı takvimi gruplaması.
  - `McpTokenService`: Koda sabit anahtar yazmadan `AspNetUserTokens` üzerinde rastgele kişisel erişim token'ı üretimi ve doğrulaması.
- **Tek Merkezden İş Kuralı Kullanımı:** MVC Controller'ları, REST API Controller'ları (`Controllers/Api`) ve MCP Araçları (`Mcp/VetClinicMcpTools.cs`) iş mantığını kopyalamadan doğrudan aynı `AppointmentService` ve `VaccinationService` metodlarını çağırır.

---

## 2. Roller, Yetkilendirme ve Demo Hesapları

Sistemde 3 rol bulunur ve tüm hassas işlemlerde hem rol tabanlı yetkilendirme (`[Authorize(Roles = ...)]`) hem de **sahiplik / IDOR koruması** uygulanır:

| Rol | Yetki Kapsamı ve Güvenlik Sınırları |
|---|---|
| **Admin** | Klinik bilgileri ve çalışma saatlerini düzenleme; hizmet ve veteriner hekim CRUD; veteriner hizmet eşleştirme ve müsaitlik tanımlama; tüm randevuları görüntüleme/onaylama/reddetme/tamamlama; tüm evcil hayvan ve aşı kayıtlarını yönetme; `/api/reports/service-summary` ve `/Admin/Reports` gelir/randevu raporlarına erişim. |
| **Veteriner** | `/VetPanel` üzerinden **yalnızca kendi randevularını** görüntüleme, onaylama/reddetme, muayene notu (`ExaminationNotes`) girip randevuyu `Tamamlandı` yapma ve kendi hastalarına aşı kaydı ekleme. Başka hekimin randevusuna ID değiştirerek erişmeye çalışırsa `403 Forbidden / AccessDenied` alır. |
| **Uye** | Kendi evcil hayvanlarını (fotoğraf dahil) ve aşı kayıtlarını yönetme; hizmete göre filtrelenen hekim ve uygun saat önerileriyle çakışma kontrollü randevu oluşturma, `Bekliyor` durumundaki randevusunu düzenleme veya iptal etme; `/Account/McpAccess` üzerinden kişisel MCP token'ını yönetme. Başka üyenin hayvan/aşı/randevu ID'sine erişimi hem MVC'de hem REST API'de hem MCP'de engellenir. |

### Otomatik Seed Demo Hesapları
Uygulama ilk çalıştırıldığında `DbSeeder` tarafından aşağıdaki hesaplar (ve her biri için rastgele kişisel MCP token'ları) otomatik oluşturulur:

| Rol | Ad Soyad | E-posta | Şifre | Kayıtlı Evcil Hayvan / Uzmanlık |
|---|---|---|---|---|
| **Admin** | Mirsad Gültaş | `b241210010@sakarya.edu.tr` | `sau` | Sistem ve Klinik Yöneticisi |
| **Veteriner** | Uzm. Vet. Hek. Recep Gültaş | `dr.recep@gultaslar.com.tr` | `vet123` | Küçük Hayvan & İç Hastalıkları (Pzt–Cum `09:30–17:30`) |
| **Veteriner** | Vet. Hek. Sena Ateş | `dr.sena@gultaslar.com.tr` | `vet123` | Yumuşak Doku Cerrahisi & Diş (Pzt, Sal, Per, Cum `10:00–18:30`) |
| **Veteriner** | Vet. Hek. Harun Arslan | `dr.harun@gultaslar.com.tr` | `vet123` | Egzotik Hayvan & Dermatoloji (Pzt–Cum `10:30–19:00`) |
| **Üye 1** | Kerem Aydın | `kerem@gultaslar.com.tr` | `uye123` | `Bethoven` (Köpek), `Kuki` (Kedi), `Cankuş` (Kuş) |
| **Üye 2** | Elif Şahin | `elif@gultaslar.com.tr` | `uye123` | `Maviş` (Sultan Papağanı — IDOR testi) |

---

## 3. Veritabanı Modeli (ER Diyagramı)

Veritabanı Entity Framework Core Code First yaklaşımıyla modellenmiştir (`Migrations/20261218163048_InitialCreate.cs`).

```mermaid
erDiagram
    ApplicationUser {
        string Id PK
        string FullName
        string Email
        string UserName
    }

    Clinic {
        int Id PK
        string Name
        string Address
        string Phone
        string Email
        timespan OpeningTime
        timespan ClosingTime
        string WorkingDays
        string Description
    }

    Service {
        int Id PK
        string Name
        string Description
        int DurationMinutes
        decimal Price
        bool IsActive
        int ClinicId FK
    }

    Veterinarian {
        int Id PK
        string FullName
        string Title
        string Specialty
        string Bio
        string Phone
        bool IsActive
        int ClinicId FK
        string UserId FK
    }

    VeterinarianService {
        int VeterinarianId PK, FK
        int ServiceId PK, FK
    }

    VeterinarianAvailability {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek
        timespan StartTime
        timespan EndTime
        bool IsActive
    }

    Pet {
        int Id PK
        string Name
        string Species
        string Breed
        datetime BirthDate
        double WeightKg
        string PhotoPath
        string OwnerId FK
    }

    VaccinationRecord {
        int Id PK
        int PetId FK
        string VaccineName
        datetime DateAdministered
        datetime NextDueDate
        string Notes
        int VeterinarianId FK
    }

    Appointment {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        int ServiceId FK
        string OwnerId FK
        datetime AppointmentDate
        int DurationMinutes
        decimal Price
        int Status
        string OwnerNotes
        string ExaminationNotes
        datetime CreatedAt
    }

    Clinic ||--o{ Service : "sunar"
    Clinic ||--o{ Veterinarian : "istihdam eder"
    ApplicationUser |o--o| Veterinarian : "hekim profili (opsiyonel 1-1)"
    Veterinarian ||--o{ VeterinarianService : "verebilir"
    Service ||--o{ VeterinarianService : "atanir"
    Veterinarian ||--o{ VeterinarianAvailability : "calisma saatleri"
    ApplicationUser ||--o{ Pet : "sahiptir"
    Pet ||--o{ VaccinationRecord : "asi gecmisi"
    Veterinarian |o--o{ VaccinationRecord : "uygular"
    Pet ||--o{ Appointment : "randevulari"
    Veterinarian ||--o{ Appointment : "bakar"
    Service ||--o{ Appointment : "hizmeti"
    ApplicationUser ||--o{ Appointment : "olusturur"
```

### Temel Tablo ve İlişki Özeti
- **`VeterinarianService`:** `Veterinarian` ↔ `Service` arasında bileşik anahtarlı (`VeterinarianId`, `ServiceId`) çoka-çok ara tablodur.
- **`Veterinarian.UserId`:** Identity kullanıcısı (`ApplicationUser`) ile opsiyonel 1-1 ilişkilidir (`DeleteBehavior.SetNull`).
- **`Appointment`:** Randevu alındığı andaki hizmet süresini (`DurationMinutes`) ve ücretini (`Price`, `decimal(10,2)`) saklar; tüm yabancı anahtarlarda istenmeyen veri kaybını önlemek için `DeleteBehavior.Restrict` tanımlıdır.
- **`VaccinationRecord` & `VeterinarianAvailability`:** İlgili evcil hayvan veya veteriner silindiğinde bağlı alt kayıtlar `DeleteBehavior.Cascade` ile temizlenir.

---

## 4. Uygulama Ekran Görüntüleri

### Ana Sayfa (Klinik Vitrini, Hizmetler ve Veteriner Kadrosu)
![Ana Sayfa](docs/screenshots/Anasayfa.png)

### Admin Paneli (Özet KPI Kartları ve Randevu Onay Yönetimi)
![Admin Paneli](docs/screenshots/Admin_Anasayfa.png)

### Admin Raporlar Ekranı (REST API `fetch()` Tüketimi ve Türkçe Veteriner Filtreleme)
![Admin Raporlar ve API Tüketimi](docs/screenshots/admin-raporlar-api.png)

### Veteriner Paneli (Hekime Özel Randevu Listesi ve Muayene Akışı)
![Veteriner Paneli](docs/screenshots/veteriner-panel.png)

### Evcil Hayvan Detay ve Aşı Takvimi
![Evcil Hayvan ve Aşı Takibi](docs/screenshots/uye-hayvan-asi.png)

### Randevu Oluşturma Ekranı (Sadeleştirilmiş Seçim Listeleri ve Varsayılan İş Günü)
![Randevu Oluşturma 1](docs/screenshots/randevu-olustur_1.png)

### Hizmete Göre Dinamik Veteriner Filtreleme ve Hafta Sonu Müsaitlik Uyarısı
![Randevu Oluşturma 2](docs/screenshots/randevu-olustur_2.png)

---

## 5. REST API Uçları ve Örnek İstek / Cevaplar

Tüm REST API uçları `Controllers/Api/` altında yer alır, yalnızca DTO (`Models/DTOs/`) döndürür ve korumalı uçlarda hem tarayıcı oturumu (`Identity.Application`) hem de kişisel `Bearer` / `X-Mcp-Token` kimlik doğrulamasını destekler. Yetkisiz API isteklerinde Login yönlendirmesi yerine doğrudan `401 Unauthorized` / `403 Forbidden` döndürülür.

### Uç Nokta Tablosu

| HTTP | Endpoint | Yetki | LINQ / İşlev | HTTP Durum Kodları |
|---|---|---|---|---|
| `GET` | `/api/veterinarians?specialty=&q=&serviceId=` | Herkese açık | Aktif veterinerleri hizmet ve müsaitlik özetleriyle listeler; `tr-TR` büyük/küçük harf duyarsız arama (uzmanlık, hizmet adı ve hekim adı) + `serviceId` filtresi uygular. | `200 OK` |
| `GET` | `/api/veterinarians/available?serviceId=&date=&veterinarianId=` | Herkese açık | Ortak `AppointmentService.GetAvailableSlotsAsync` ile hizmet süresine göre çakışmasız 30 dk adımlı uygun slotları hesaplar. | `200 OK`, `400 Bad Request`, `404 Not Found` |
| `GET` | `/api/pets/{id}/vaccinations` | Giriş Yapmış (Cookie / Token) | Ortak `VaccinationService` ile geçmiş ve yaklaşan aşı takvimini döner; üye başka üyenin `PetId`'sine erişemez (IDOR koruması). | `200 OK`, `401 Unauthorized`, `403 Forbidden`, `404 Not Found` |
| `GET` | `/api/reports/service-summary?from=&to=` | Sadece `Admin` | LINQ `GroupBy` ile hizmet bazlı toplam/durum dağılımı, aktif gelir ve tamamlanan gelir özetini hesaplar (`/Admin/Reports` arayüzü bu ucu `fetch()` ile tüketir). | `200 OK`, `400 Bad Request`, `401 Unauthorized`, `403 Forbidden` |
| `POST` | `/api/appointments` | Giriş Yapmış (Cookie / Token) | Ortak `AppointmentService.CreateAppointmentAsync` ile sahiplik, müsaitlik ve çakışma kontrollerinden geçirerek yeni randevu oluşturur. | `201 Created`, `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`, `404 Not Found` |

### Örnek 1: Türkçe Kültürlü Veteriner & Hizmet Araması (`GET /api/veterinarians?specialty=mikroçip`)

**İstek:**
```http
GET /api/veterinarians?specialty=mikro%C3%A7ip HTTP/1.1
Host: localhost:5000
```

**Cevap (`200 OK`):**
```json
[
  {
    "id": 3,
    "fullName": "Harun Arslan",
    "title": "Vet. Hek.",
    "specialty": "Egzotik Hayvan & Dermatoloji",
    "bio": "Kuş, kanatlı ve egzotik hayvan muayenelerinin yanı sıra dermatolojik hastalıkların tanı ve tedavisini yürütmektedir.",
    "phone": "0534 538 54 03",
    "services": [
      { "serviceId": 8, "name": "Kimliklendirme ve Kayıt: Mikroçip Uygulaması", "durationMinutes": 30, "price": 1000.0 }
    ],
    "availabilities": [
      { "dayOfWeek": 1, "dayName": "Pazartesi", "startTime": "10:30", "endTime": "19:00" }
    ]
  },
  {
    "id": 2,
    "fullName": "Sena Ateş",
    "title": "Vet. Hek.",
    "specialty": "Yumuşak Doku Cerrahisi & Diş",
    "bio": "Yumuşak doku cerrahisi, kısırlaştırma operasyonları, acil müdahale ve veteriner diş sağlığı üzerine çalışmaktadır.",
    "phone": "0533 538 54 02",
    "services": [
      { "serviceId": 8, "name": "Kimliklendirme ve Kayıt: Mikroçip Uygulaması", "durationMinutes": 30, "price": 1000.0 }
    ],
    "availabilities": [
      { "dayOfWeek": 1, "dayName": "Pazartesi", "startTime": "10:00", "endTime": "18:30" }
    ]
  }
]
```

### Örnek 2: Admin Hizmet & Gelir Raporu (`GET /api/reports/service-summary`)

**İstek:**
```http
GET /api/reports/service-summary HTTP/1.1
Host: localhost:5000
Authorization: Bearer <KISISEL_MCP_TOKEN>
```

**Cevap (`200 OK`):**
```json
{
  "from": null,
  "to": null,
  "grandTotalAppointments": 4,
  "grandTotalRevenue": 2630.0,
  "grandCompletedRevenue": 650.0,
  "services": [
    {
      "serviceId": 6,
      "serviceName": "Egzotik Hayvan Muayenesi",
      "totalAppointments": 2,
      "pendingCount": 2,
      "approvedCount": 0,
      "completedCount": 0,
      "cancelledOrRejectedCount": 0,
      "totalRevenue": 1500.0,
      "completedRevenue": 0.0
    },
    {
      "serviceId": 1,
      "serviceName": "Genel Sağlık Muayenesi",
      "totalAppointments": 1,
      "pendingCount": 0,
      "approvedCount": 0,
      "completedCount": 1,
      "cancelledOrRejectedCount": 0,
      "totalRevenue": 650.0,
      "completedRevenue": 650.0
    },
    {
      "serviceId": 2,
      "serviceName": "Yıllık Aşı ve Bağışıklık Takibi",
      "totalAppointments": 1,
      "pendingCount": 0,
      "approvedCount": 1,
      "completedCount": 0,
      "cancelledOrRejectedCount": 0,
      "totalRevenue": 480.0,
      "completedRevenue": 0.0
    }
  ]
}
```

### Örnek 3: Randevu Oluşturma — Başarılı (`201 Created`) ve Çakışma Engeli (`400 Bad Request`)

**İstek:**
```http
POST /api/appointments HTTP/1.1
Host: localhost:5000
Authorization: Bearer <KISISEL_MCP_TOKEN>
Content-Type: application/json

{
  "petId": 1,
  "serviceId": 1,
  "veterinarianId": 1,
  "appointmentDate": "2026-12-21T10:00:00",
  "ownerNotes": "Yıllık rutin kontrol"
}
```

**Başarılı Cevap (`201 Created`):**
```json
{
  "id": 5,
  "petId": 1,
  "petName": "Bethoven",
  "serviceId": 1,
  "serviceName": "Genel Sağlık Muayenesi",
  "veterinarianId": 1,
  "veterinarianName": "Uzm. Vet. Hek. Recep Gültaş",
  "appointmentDate": "2026-12-21T10:00:00",
  "durationMinutes": 30,
  "price": 650.0,
  "status": "Bekliyor",
  "ownerNotes": "Yıllık rutin kontrol",
  "createdAt": "2026-12-18T21:30:00"
}
```

**Çakışan Saatte Tekrar İstek Cevabı (`400 Bad Request`):**
```json
{
  "error": "Seçilen hekimin 10:00 - 10:30 saatleri arasında başka bir randevusu bulunmaktadır."
}
```

---

## 6. Yapay Zekâ Entegrasyonu — MCP Sunucusu

Uygulama, `ModelContextProtocol.AspNetCore` (v2.5.0) paketiyle **`/mcp`** adresinde **Streamable HTTP** tabanlı bir MCP sunucusu yayınlar.

### Güvenlik ve Yetkilendirme Mimarisi
- **Kullanıcı Bazlı Token:** Kod veya `appsettings.json` içinde hiçbir sabit anahtar bulunmaz. Her kullanıcıya çalışma zamanında rastgele üretilen kişisel token, mevcut Identity `AspNetUserTokens` tablosunda (`LoginProvider = "Mcp"`, `Name = "AccessToken"`) saklanır.
- **Kimlik Doğrulama:** `McpTokenAuthenticationHandler`, `Authorization: Bearer <KISISEL_MCP_TOKEN>` veya `X-Mcp-Token: <KISISEL_MCP_TOKEN>` başlığını doğrulayarak kullanıcının `ClaimsPrincipal` ve rol bilgisini oluşturur. Token'sız veya geçersiz istekler **`401 Unauthorized`** ile reddedilir.
- **Sahiplik (IDOR) ve Ortak İş Kuralları:** MCP araçları `IHttpContextAccessor` üzerinden giriş yapan kullanıcının kimliğini okur ve doğrudan `AppointmentService` ile `VaccinationService` sınıflarını çağırır. Bu sayede bir üye MCP üzerinden başka bir üyenin evcil hayvanının aşı takvimini göremez veya adına randevu açamaz.
- **Kullanıcı Arayüzü:** Giriş yapan her kullanıcı üst menüdeki **MCP / API** (`/Account/McpAccess`) sayfasından kendi token'ını kopyalayabilir veya yenileyebilir.

### Sunulan 4 MCP Aracı (`Mcp/VetClinicMcpTools.cs`)

| Araç Adı | Parametreler | Görev ve İş Kuralı |
|---|---|---|
| `hizmetleri_listele` | *(yok)* | Aktif klinik hizmetlerini (ID, ad, süre, ücret) ve aktif veteriner hekimleri (ID, ad, uzmanlık, verebildikleri hizmet ID'leri) JSON olarak döner. |
| `uygun_saatler` | `hizmetId` (`int`), `tarih` (`yyyy-MM-dd`) | `AppointmentService.GetAvailableSlotsAsync` ile seçilen hizmet ve tarih için çakışmasız boş randevu saatlerini listeler. |
| `asi_takvimi` | `hayvanAdi` (`string`) | `VaccinationService.GetPetVaccinationScheduleAsync` ile evcil hayvanın geçmiş ve yaklaşan aşılarını getirir (üyeler yalnızca kendi hayvanlarını görür). |
| `randevu_olustur` | `hayvanAdi`, `hizmetId`, `veterinerId`, `tarihSaat` (`yyyy-MM-dd HH:mm`), `notlar` (opsiyonel) | Kullanıcının yalnızca kendi hayvanı için `AppointmentService.CreateAppointmentAsync` üzerinden müsaitlik ve çakışma kontrollü yeni `Bekliyor` randevusu oluşturur. |

### Örnek MCP Araç Çıktısı (`asi_takvimi("Bethoven")`)
```json
{
  "basarili": true,
  "asiTakvimi": {
    "PetId": 1,
    "PetName": "Bethoven",
    "Species": "Köpek",
    "Breed": "St. Bernard",
    "OwnerName": "Kerem Aydın",
    "PastVaccinations": [
      {
        "Id": 1,
        "VaccineName": "Karma Aşı",
        "DateAdministered": "2026-06-18T00:00:00",
        "NextDueDate": "2027-06-18T00:00:00",
        "Notes": "Yan etki gözlenmedi, genel kondisyon mükemmel.",
        "VeterinarianName": "Uzm. Vet. Hek. Recep Gültaş",
        "Status": "Tamamlandı"
      }
    ],
    "UpcomingVaccinations": [
      {
        "Id": 2,
        "VaccineName": "Kuduz Aşısı",
        "DateAdministered": "2025-12-29T00:00:00",
        "NextDueDate": "2026-12-29T00:00:00",
        "Notes": "Yaklaşan yıllık kuduz aşısı dozu.",
        "VeterinarianName": "Uzm. Vet. Hek. Recep Gültaş",
        "Status": "Yaklaşan"
      }
    ]
  }
}
```

### MCP Inspector ile Test Adımları
1. Web uygulamasını çalıştırın ve tarayıcıdan bir hesapla (ör. `kerem@gultaslar.com.tr` / `uye123`) giriş yapıp üst menüdeki **MCP / API** sayfasından kişisel token'ınızı kopyalayın.
2. İkinci bir terminalde MCP Inspector'ı başlatın:
   ```bash
   npx @modelcontextprotocol/inspector
   ```
3. Açılan arayüzde:
   - **Transport Type:** `Streamable HTTP`
   - **URL:** `http://localhost:<port>/mcp`
   - **Header:** `Authorization: Bearer <KISISEL_MCP_TOKEN>`
   bilgilerini girip **Connect** butonuna tıklayın ve **Tools** sekmesinden 4 aracı doğrudan test edin.

### MCP Inspector Canlı Araç Çağrısı Ekran Görüntüsü
![MCP Inspector Canlı Test](docs/screenshots/07-mcp-inspector.png)

---

## 7. Kurulum ve Çalıştırma

### Gereksinimler
- **.NET 10 SDK (LTS)**
- *(Opsiyonel, MCP Inspector testi için)* Node.js / `npx`

### Adımlar
1. Depoyu klonlayın ve proje dizinine geçin:
   ```bash
   git clone https://github.com/MssraidGault/VetClinic-Appointment-System.git
   cd VetClinic-Appointment-System
   ```
2. Uygulamayı derleyip çalıştırın:
   ```bash
   dotnet run --project VetClinicSystem/VetClinicSystem.csproj
   ```
3. **Otomatik Veritabanı Kurulumu:** Uygulama ilk açılışta `Program.cs` içindeki `Database.MigrateAsync()` ve `DbSeeder.SeedAsync()` çağrılarıyla `VetClinicSystem/vetclinic.db` SQLite veritabanını, tüm tabloları, rolleri, demo kullanıcılarını (kişisel rastgele MCP token'larıyla birlikte), kliniği, 9 hizmeti, 3 veterineri, 4 evcil hayvanı, 6 aşı kaydını ve 4 örnek randevuyu otomatik olarak oluşturur.
4. Terminalde gösterilen yerel adres (`http://localhost:<port>`) üzerinden tarayıcıda uygulamayı açabilirsiniz.
