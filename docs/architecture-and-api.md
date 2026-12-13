# Sistem Mimarisi, REST API ve MCP Sunucusu Tasarımı

Bu doküman, **Veteriner Kliniği Randevu ve Hasta Takip Sistemi** (ASP.NET Core MVC .NET 10 LTS, Entity Framework Core Code First, ASP.NET Core Identity & `ModelContextProtocol.AspNetCore`) için katmanlı mimari yaklaşımını, ortak servis katmanı iş kurallarını, rol bazlı yetkilendirme ve IDOR koruma mekanizmalarını, REST API sözleşmesini ve MCP (Model Context Protocol) sunucu araçlarını tanımlar.

Veritabanı tabloları ve ilişkileri için bkz. [`docs/database-schema.md`](./database-schema.md).

---

## 1. Katmanlı Mimari ve Ortak Servis Katmanı

Sistem; **MVC Arayüzü**, **REST API** ve **MCP Sunucusu** olmak üzere üç farklı erişim kanalını tek bir **Ortak Servis (İş Mantığı) Katmanı** üzerinde birleştiren katmanlı bir mimari ile tasarlanmıştır.

```mermaid
flowchart TD
    subgraph Presentation["Sunum / Erişim Katmanları"]
        MVC["ASP.NET Core MVC Controllers (Razor Views + Bootstrap 5)"]
        API["REST API Controllers (JSON DTO + ProblemDetails)"]
        MCP["MCP Sunucusu (ModelContextProtocol.AspNetCore)"]
    end

    subgraph Auth["Güvenlik ve Kimlik Bağlamı"]
        ID["ASP.NET Core Identity ve Resource-Based Authorization"]
    end

    subgraph Application["Ortak Servis Katmanı (Business Logic)"]
        AS["IAppointmentService"]
        VS["IVaccinationService"]
        PS["IPetService"]
        CS["IClinicAndServiceManager"]
        VTS["IVeterinarianService"]
        RS["IReportService"]
    end

    subgraph Data["Veri Erişim Katmanı"]
        CTX["Entity Framework Core (ApplicationDbContext + LINQ)"]
        DB[("SQLite / PostgreSQL")]
    end

    MVC --> ID
    API --> ID
    MCP --> ID

    ID --> AS
    ID --> VS
    ID --> PS
    ID --> CS
    ID --> VTS
    ID --> RS

    AS --> CTX
    VS --> CTX
    PS --> CTX
    CS --> CTX
    VTS --> CTX
    RS --> CTX
    CTX --> DB
```

### 1.1. Ortak Servis Katmanının Amacı
- **Tek Doğruluk Kaynağı (Single Source of Truth):** Randevu oluşturma, uygun saat hesaplama, aşı takvimi sorgulama ve sahiplik denetimi gibi tüm iş kuralları Controller veya MCP Tool sınıfları içine değil, `Services/` altındaki ortak servis sınıflarına yazılır.
- **Tutarlı İş Kuralları:** Bir üye randevuyu ister MVC formundan, ister REST API üzerinden, ister bir yapay zekâ asistanı aracılığıyla MCP `randevu_olustur` aracıyla oluştursun; **aynı `IAppointmentService.CreateAppointmentAsync(...)` metodu** çalışır. Böylece hiçbir kanal çakışma kontrolünü, hizmet süresi hesabını veya yetki doğrulamasını atlayamaz.
- **İnce Sunum Katmanı (Thin Controllers / Thin MCP Tools):**
  - **MVC Controllers:** Sadece ModelState/ViewModel bağlama, servis çağrısı ve View/Redirect dönüşü yapar.
  - **REST API Controllers:** Request DTO alır, servisi çağırır, sonucu uygun HTTP durum kodu ve Response DTO ile döner.
  - **MCP Tools:** Yapay zekâ modelinden gelen parametreleri alır, doğrulanmış `ClaimsPrincipal` kimliğini servise aktarır ve yapılandırılmış JSON sonucu döndürür.

### 1.2. Hizmet Süresi Dahil Randevu Çakışma Hesabı

Randevular yalnızca başlangıç saatine göre değil, seçilen hizmetin (`Service.DurationMinutes`) kapsadığı zaman aralığına göre değerlendirilir.

1. **Bitiş Saati Hesabı (Sunucu Tarafı):**
   - İstemciden yalnızca `StartDateTime` ve `ServiceId` alınır; `EndDateTime` istemciye bırakılmaz, sunucu tarafından hesaplanır:
     $$\text{EndDateTime} = \text{StartDateTime} + \text{Service.DurationMinutes}$$
2. **Ön Kontroller:**
   - `StartDateTime` geçmiş bir tarih/saat olamaz.
   - Seçilen `Clinic`, `Service` ve `Veterinarian` kayıtları aktif (`IsActive == true`) olmalıdır.
   - Seçilen `Veterinarian`, ilgili `Service` hizmetini verebilen yetkin hekimler arasında (`VeterinarianServices`) yer almalıdır.
3. **Klinik Çalışma Saatleri ve Veteriner Müsaitliği Kontrolü:**
   - Randevunun başlangıç ve bitiş saatleri, kliniğin `[OpeningTime, ClosingTime]` aralığı ve çalışma günleri içinde olmalıdır.
   - Seçilen veterinerin `StartDateTime.DayOfWeek` günü için `IsAvailable == true` olan bir `VetAvailability` kaydı bulunmalı ve randevu bu dilimin tamamen içinde kalmalıdır:
     $$\text{availability.StartTime} \le \text{StartDateTime.TimeOfDay} \quad \text{ve} \quad \text{EndDateTime.TimeOfDay} \le \text{availability.EndTime}$$
4. **Zaman Aralığı Çakışma Kontrolü (Interval Overlap):**
   - Aynı `VeterinarianId` için yalnızca zaman dilimini aktif olarak bloklayan `Pending` (Bekliyor) ve `Approved` (Onaylandı) durumundaki randevular çakışma kontrolüne dâhil edilir (`Rejected` ve `Cancelled` randevular slotu yeniden boşa çıkarır).
   - İki yarı açık zaman aralığı `[yeniBaslangic, yeniBitis)` ve `[mevcutBaslangic, mevcutBitis)` aşağıdaki koşul sağlandığında çakışır:
     ```csharp
     bool hasConflict = await _context.Appointments.AnyAsync(a =>
         a.VeterinarianId == request.VeterinarianId &&
         (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved) &&
         request.StartDateTime < a.EndDateTime &&
         calculatedEndDateTime > a.StartDateTime);
     ```
   - *Örnek:* 10:00–10:30 arasında mevcut bir randevu varken, 10:30–11:00 için yeni bir randevu alınabilir (`10:30 < 10:30` false olduğu için uç uca randevular çakışma sayılmaz); ancak 10:15–10:45 veya 09:45–10:15 talepleri çakışma hatası verir.
5. **Eşzamanlılık (Concurrency) Güvenliği:**
   - İki kullanıcının aynı milisaniyede aynı slota istek atması durumunda çift randevuyu önlemek için oluşturma işlemi veritabanı transaction'ı içinde ve veteriner bazlı kilit / tekrar doğrulama (veya uygun izolasyon seviyesi) ile yürütülür.

### 1.3. Randevu Onay Akışı (`Bekliyor / Onaylandı / Reddedildi`)

Randevular oluşturulduğunda doğrudan onaylı açılmaz; klinik işleyişine uygun bir durum makinesi (State Machine) üzerinden ilerler:

```mermaid
stateDiagram-v2
    [*] --> Pending : Üye randevu oluşturur
    Pending --> Approved : Veteriner / Admin onaylar
    Pending --> Rejected : Veteriner / Admin reddeder
    Pending --> Cancelled : Üye / Admin iptal eder
    Approved --> Completed : Muayene tamamlanır (muayene notu girilir)
    Approved --> Cancelled : Randevu saatinden önce iptal edilir
    Rejected --> [*]
    Cancelled --> [*]
    Completed --> [*]
```

| Durum (`Status`) | Türkçe Karşılığı | Slotu Bloklar mı? | Geçiş Yetkisi | Açıklama |
| :--- | :--- | :---: | :--- | :--- |
| `Pending` | Bekliyor | Evet | Sistem (Oluşturma anı) | Üye randevuyu oluşturduğunda başlangıç durumudur. |
| `Approved` | Onaylandı | Evet | `Veteriner` (atanan), `Admin` | Randevu kesinleşmiştir; takvimde onaylı görünür. |
| `Rejected` | Reddedildi | Hayır | `Veteriner` (atanan), `Admin` | Hekim/klinik uygun görmediğinde reddedilir; zaman dilimi tekrar müsait olur. |
| `Cancelled` | İptal Edildi | Hayır | `Üye` (kendi randevusu), `Admin` | Randevu saatinden önce iptal edildiğinde zaman dilimi serbest kalır. |
| `Completed` | Tamamlandı | Hayır (Geçmiş) | `Veteriner` (atanan), `Admin` | Muayene gerçekleştirildiğinde `ExaminationNotes` ile kapatılır. |

---

## 2. Rol Bazlı Yetkilendirme ve IDOR Koruması

Kimlik doğrulama ve yetkilendirme **ASP.NET Core Identity** üzerine kuruludur. Tüm MVC, REST API ve MCP uçları varsayılan olarak en az ayrıcalık (Least Privilege) prensibiyle korunur.

### 2.1. Roller ve Yetki Matrisi

| Modül / İşlem | `Admin` | `Veteriner` | `Üye` (Hayvan Sahibi) |
| :--- | :---: | :---: | :---: |
| Klinik ve hizmet tanımlama / güncelleme / silme | Tam Yetki | Salt Okunur | Salt Okunur |
| Veteriner profili oluşturma ve hizmet eşleştirme | Tam Yetki | Kendi Profili (Sınırlı) | Salt Okunur |
| Veteriner çalışma / müsaitlik saatleri (`VetAvailability`) | Tam Yetki | Yalnızca Kendi Saatleri | Salt Okunur |
| Evcil hayvan (`Pet`) CRUD | Tüm Kayıtlar | Randevulu Hastalar (Okuma) | Yalnızca Kendi Hayvanları |
| Aşı kaydı (`VaccinationRecord`) ekleme / güncelleme | Tam Yetki | Kendi/Klinik Hastaları | Salt Okunur (Kendi Hayvanları) |
| Randevu oluşturma (`Appointment`) | Tam Yetki | — | Yalnızca Kendi Hayvanı İçin |
| Randevu onaylama / reddetme / muayene notu girme | Tüm Randevular | Yalnızca Kendisine Atananlar | Yetkisiz |
| Randevu iptali | Tüm Randevular | — | Yalnızca Kendi Randevuları |
| Raporlama uçları (Klinik / Hekim yoğunluğu) | Tam Yetki | Yalnızca Kendi İstatistikleri | Yetkisiz |
| MCP araçları (`uygun_saatler`, `asi_takvimi`, `randevu_olustur`) | Tüm Kapsam | Yetki Kapsamı Dahilinde | Yalnızca Kendi Hesap Kapsamı |

### 2.2. IDOR (Insecure Direct Object Reference) Koruması

IDOR zafiyeti, bir kullanıcının URL'deki veya istek gövdesindeki kimlik değerini değiştirerek (`/Pets/Details/15`, `/Appointments/Cancel/88`, `/api/pets/15`, `asi_takvimi(petId: 15)`) başka bir kullanıcıya ait verilere erişmesi veya değişiklik yapmasıdır. Sistemde IDOR zafiyeti **katmanlı savunma (Defense in Depth)** ile engellenir:

1. **Kimlik Bilgisini İstemciden Almama:**
   - Hiçbir MVC formu, REST API DTO'su veya MCP aracı `OwnerId` / `UserId` bilgisini istemciden güvenilir girdi olarak kabul etmez.
   - Aktif kullanıcı kimliği her zaman sunucu tarafında kimliği doğrulanmış oturumdan (`User.FindFirstValue(ClaimTypes.NameIdentifier)`) elde edilir.
2. **Servis ve Sorgu Düzeyinde Sahiplik Filtresi (Query-Level Ownership Check):**
   - `Üye` rolündeki bir kullanıcı için tekil kayıt veya liste sorguları doğrudan `OwnerId == currentUserId` koşulu ile filtrelenir:
     ```csharp
     // Örnek: Üye başka bir üyenin Pet kaydını URL'den (/Pets/Details/42) çekemez
     var pet = await _context.Pets
         .AsNoTracking()
         .FirstOrDefaultAsync(p => p.Id == petId && (isStaff || p.OwnerId == currentUserId));

     if (pet is null)
         return Result<PetDetailDto>.NotFound();
     ```
   - `Appointment` oluştururken de gönderilen `PetId` değerinin gerçekten `currentUserId` kullanıcısına ait olup olmadığı (`Pet.OwnerId == currentUserId`) servis katmanında doğrulanır. Aksi hâlde başka üyenin hayvanı adına randevu açılamaz.
3. **Kaynak Tabanlı Yetkilendirme (ASP.NET Core Resource-Based Authorization):**
   - Kritik güncelleme/silme işlemlerinde `IAuthorizationService` ve özel `AuthorizationHandler` (`PetOwnerOrAdminHandler`, `AppointmentAccessHandler`) kullanılarak hem rol hem de kayıt sahipliği merkezi olarak denetlenir.
4. **Veteriner Kapsam Kısıtı:**
   - `Veteriner` rolündeki bir kullanıcı yalnızca kendi `Veterinarian.UserId == currentUserId` eşleşmesine bağlı randevuları onaylayabilir, reddedebilir veya tamamlayabilir; başka bir hekime atanmış randevunun durumunu URL manipülasyonuyla değiştiremez.
5. **Bilgi Sızdırmayı Önleyen Hata Yanıtları:**
   - Bir üye kendisine ait olmayan bir `PetId` veya `AppointmentId` için istek yaptığında, kaydın sistemde var olup olmadığını ifşa etmemek adına API tarafında `403 Forbidden` veya `404 Not Found` (tercihen tekil kaynak aramalarında `404 Not Found`, yetkisiz aksiyonlarda `403 Forbidden`) döndürülür ve detaylı iç hata mesajı paylaşılmaz.

---

## 3. REST API Uçları Tasarımı

REST API, `/api/v1/...` (veya `/api/...`) öneki altında JSON formatında hizmet verir. Tüm uçlar **Entity Framework sınıflarını doğrudan döndürmez**; her uç için özel **Request ve Response DTO** sınıfları kullanılır.

### 3.1. DTO Kullanımı ve Avantajları
- **Güvenlik (Over-Posting & Veri Sızıntısı Koruması):** `ApplicationUser` içindeki `PasswordHash`, `SecurityStamp` gibi Identity alanları veya istemcinin değiştirmemesi gereken `Appointment.Status`, `Appointment.TotalPrice`, `Appointment.OwnerId` alanları DTO sözleşmesiyle dışarıya kapatılır.
- **Serileştirme Kararlılığı:** Entity sınıflarındaki çift yönlü navigation property'lerin (`Pet -> Appointments -> Pet`) yol açabileceği döngüsel JSON referans hataları ortadan kalkar.
- **İnce Veri Taşıma (Projection):** EF Core LINQ sorgularında `.Select(x => new ...Dto { ... })` projeksiyonu kullanılarak veritabanından yalnızca gerekli sütunlar çekilir.

### 3.2. HTTP Durum Kodları ve Hata Formatı

| HTTP Kodu | Anlamı | Kullanım Senaryosu |
| :---: | :--- | :--- |
| `200 OK` | Başarılı Okuma / Güncelleme | Listeleme, detay görüntüleme, rapor sorguları, durum güncelleme |
| `201 Created` | Kaynak Oluşturuldu | Yeni `Pet`, `Appointment`, `VaccinationRecord` kaydı (`Location` başlığı ile) |
| `204 No Content` | İçeriksiz Başarılı İşlem | Silme (`DELETE`) veya gövdesiz iptal işlemleri |
| `400 Bad Request` | Geçersiz İstek / İş Kuralı Hatası | DTO validasyon hatası, geçmiş tarih, çalışma saati dışı talep, randevu çakışması |
| `401 Unauthorized` | Kimlik Doğrulanmadı | Oturum/token eksik veya geçersiz |
| `403 Forbidden` | Yetki Yetersiz | Rol yetkisi eksikliği (ör. `Üye`'nin rapor ucuna veya onay ucuna erişmeye çalışması) |
| `404 Not Found` | Kaynak Bulunamadı | Geçersiz ID veya IDOR koruması gereği kullanıcıya ait olmayan kaynak |
| `409 Conflict` | Durum / Çakışma İhlali | Aynı slota çakışan randevu veya geçersiz durum geçişi (opsiyonel olarak `400` yerine daha semantik raporlama için) |

Hata yanıtları ASP.NET Core standardı olan **RFC 7807 `ProblemDetails`** formatında döndürülür:

```json
{
  "type": "https://httpstatuses.com/400",
  "title": "Randevu çakışması",
  "status": 400,
  "detail": "Seçilen veteriner hekim 2026-12-18 10:00 - 10:30 saatleri arasında başka bir randevuya sahiptir.",
  "instance": "/api/appointments"
}
```

### 3.3. Uç Nokta (Endpoint) Kataloğu

#### Klinik, Hizmet ve Veteriner Uçları
| Metot | Uç Nokta | Yetki | LINQ Filtre Parametreleri | Açıklama |
| :---: | :--- | :--- | :--- | :--- |
| `GET` | `/api/clinics` | Herkes / Oturumlu | `isActive` | Aktif klinikleri ve çalışma saatlerini listeler (`200`). |
| `GET` | `/api/services` | Herkes / Oturumlu | `clinicId`, `minPrice`, `maxPrice`, `search` | Hizmetleri süre ve ücret bilgisiyle filtreler (`200`). |
| `GET` | `/api/veterinarians` | Herkes / Oturumlu | `clinicId`, `serviceId`, `specialization` | Belirli hizmeti veren veya uzmanlığa sahip hekimleri listeler (`200`). |
| `GET` | `/api/veterinarians/{id}/available-slots` | Oturumlu | `date` (zorunlu), `serviceId` (zorunlu) | Hizmet süresini ve çakışmaları dikkate alarak boş saat dilimlerini döner (`200` / `400` / `404`). |

#### Evcil Hayvan ve Aşı Takibi Uçları
| Metot | Uç Nokta | Yetki | LINQ Filtre Parametreleri | Açıklama |
| :---: | :--- | :--- | :--- | :--- |
| `GET` | `/api/pets` | `Üye`, `Veteriner`, `Admin` | `species`, `search` | `Üye` için yalnızca kendi hayvanlarını, `Admin` için tümünü listeler (`200`). |
| `GET` | `/api/pets/{id}` | `Üye` (Sahip), `Veteriner`, `Admin` | — | Evcil hayvan detay DTO'su döner; başkasının kaydıysa `404`/`403`. |
| `POST` | `/api/pets` | `Üye`, `Admin` | — | Yeni evcil hayvan ekler (`201 Created` / `400`). |
| `GET` | `/api/vaccinations` | `Üye`, `Veteriner`, `Admin` | `petId`, `upcomingOnly`, `withinDays` | LINQ ile geçmiş veya önümüzdeki N gün içindeki aşıları filtreler (`200`). |
| `POST` | `/api/vaccinations` | `Veteriner`, `Admin` | — | Yeni aşı uygulaması ve `NextDueDate` kaydı oluşturur (`201 Created` / `400`). |

#### Randevu ve LINQ Filtreli Raporlama Uçları
| Metot | Uç Nokta | Yetki | LINQ Filtre Parametreleri | Açıklama |
| :---: | :--- | :--- | :--- | :--- |
| `GET` | `/api/appointments` | `Üye`, `Veteriner`, `Admin` | `status`, `from`, `to`, `veterinarianId`, `petId`, `page`, `pageSize` | Rol kapsamına göre filtrelenmiş ve sayfalanmış randevu listesi (`200`). |
| `GET` | `/api/appointments/{id}` | `Üye` (Sahip), `Veteriner` (Atanan), `Admin` | — | Tekil randevu detayı (`200` / `404`). |
| `POST` | `/api/appointments` | `Üye`, `Admin` | — | Çakışma ve müsaitlik kontrollü yeni randevu oluşturur (`201 Created` / `400` / `404`). |
| `PATCH` | `/api/appointments/{id}/status` | `Veteriner` (Atanan), `Admin` | — | Randevuyu `Approved`, `Rejected` veya `Completed` durumuna geçirir (`200` / `400` / `404`). |
| `DELETE` | `/api/appointments/{id}` | `Üye` (Sahip), `Admin` | — | Randevuyu `Cancelled` durumuna alır (`204` / `400` / `404`). |
| `GET` | `/api/reports/appointments-summary` | `Admin`, `Veteriner` | `from`, `to`, `clinicId`, `veterinarianId` | LINQ `GroupBy` ile durum dağılımı, toplam gelir ve hizmet bazlı yoğunluk raporu (`200`). |
| `GET` | `/api/reports/upcoming-vaccinations` | `Admin`, `Veteriner` | `days=30`, `species` | Önümüzdeki X gün içinde dozu yaklaşan hastaların raporunu döner (`200`). |

### 3.4. Örnek DTO Sözleşmeleri

**İstek — `POST /api/appointments` (`CreateAppointmentRequestDto`):**
```json
{
  "petId": 4,
  "veterinarianId": 2,
  "serviceId": 1,
  "startDateTime": "2026-12-18T10:30:00",
  "ownerNotes": "Son iki gündür iştahsızlık var, genel kontrol rica ediyorum."
}
```
> **Not:** `ownerId`, `endDateTime`, `status` ve `totalPrice` alanları istek DTO'sunda yer almaz; tamamen sunucu tarafında belirlenir.

**Başarılı Yanıt — `201 Created` (`AppointmentResponseDto`):**
```json
{
  "id": 107,
  "petId": 4,
  "petName": "Pati",
  "veterinarianId": 2,
  "veterinarianName": "Dr. Selin Demir",
  "serviceId": 1,
  "serviceName": "Genel Muayene",
  "durationMinutes": 30,
  "startDateTime": "2026-12-18T10:30:00",
  "endDateTime": "2026-12-18T11:00:00",
  "status": "Pending",
  "totalPrice": 650.00,
  "ownerNotes": "Son iki gündür iştahsızlık var, genel kontrol rica ediyorum."
}
```

**LINQ Filtreli Rapor Yanıtı — `GET /api/reports/appointments-summary?from=2026-12-01&to=2026-12-31` (`200 OK`):**
```json
{
  "periodStart": "2026-12-01",
  "periodEnd": "2026-12-31",
  "totalAppointments": 48,
  "countsByStatus": {
    "Pending": 6,
    "Approved": 14,
    "Completed": 22,
    "Rejected": 2,
    "Cancelled": 4
  },
  "estimatedRevenue": 28450.00,
  "topServices": [
    { "serviceName": "Genel Muayene", "count": 21, "revenue": 13650.00 },
    { "serviceName": "Karma Aşı", "count": 15, "revenue": 7500.00 }
  ]
}
```

---

## 4. MCP Sunucusu Araçları (`ModelContextProtocol.AspNetCore`)

Sistem, yapay zekâ asistanlarının (Claude, ChatGPT, IDE ajanları vb.) veteriner kliniği verilerini güvenli biçimde sorgulayabilmesi ve randevu oluşturabilmesi için **`ModelContextProtocol.AspNetCore`** (resmî MCP C# SDK) kullanarak gömülü bir MCP sunucusu barındırır.

### 4.1. Mimari Entegrasyon ve Kullanıcıya Özel Yetki Kapsamı (User-Scoped Authorization)

- **Ortak Servis Kullanımı:** MCP araç sınıfları (`[McpServerToolType]`), ASP.NET Core Dependency Injection konteynerinden doğrudan `IAppointmentService`, `IVaccinationService` ve `IPetService` servislerini enjekte eder. Veritabanına (`ApplicationDbContext`) doğrudan erişmez.
- **Kimlik Doğrulama Zorunluluğu:** MCP HTTP endpoint'i (ör. `/mcp`), ASP.NET Core Authentication/Authorization middleware'i ile korunur (`RequireAuthorization()`). Anonim çağrılar reddedilir.
- **Kullanıcıya Özel Yetki Kapsamı:**
  - Her MCP aracı çağrıldığında oturum açmış kullanıcının kimliği (`ClaimTypes.NameIdentifier`) ve rolü (`ClaimTypes.Role`), `IHttpContextAccessor` üzerinden `ICurrentUserService` ile alınır.
  - Yapay zekâ modelinin prompt enjeksiyonu veya hatalı parametre üretimi yoluyla başka bir kullanıcının verisine ulaşmasını engellemek için **hiçbir MCP aracı `ownerId` veya `userId` parametresi kabul etmez**.
  - `Üye` rolündeki kullanıcı adına çalışan MCP oturumu, yalnızca kendi evcil hayvanlarının aşı takvimini okuyabilir ve yalnızca kendi evcil hayvanı için randevu oluşturabilir.
  - Veri yazan araç çağrıları (`randevu_olustur`) kullanıcı kimliği, zaman damgası ve sonuç durumu ile yapılandırılmış log (audit log) olarak kaydedilir.

### 4.2. Tanımlanan MCP Araçları

| Araç Adı | Türü | Yetki Kapsamı | Çağırdığı Ortak Servis |
| :--- | :--- | :--- | :--- |
| `uygun_saatler` | Salt Okunur (Query) | Oturumlu tüm roller | `IAppointmentService.GetAvailableSlotsAsync(...)` |
| `asi_takvimi` | Salt Okunur (User-Scoped) | `Üye` (kendi hayvanları), `Veteriner`/`Admin` | `IVaccinationService.GetVaccinationScheduleAsync(...)` |
| `randevu_olustur` | **Veri Yazan (Mutating)** | `Üye` (kendi hayvanı), `Admin` | `IAppointmentService.CreateAppointmentAsync(...)` |
| `randevularim` *(Yardımcı)* | Salt Okunur (User-Scoped) | `Üye` (kendi randevuları), `Veteriner` (atananlar) | `IAppointmentService.GetAppointmentsForCurrentUserAsync(...)` |

---

#### Araç 1: `uygun_saatler` (Salt Okunur)
Belirli bir tarih ve hizmet için klinik çalışma saatleri, veteriner hekimin `VetAvailability` dilimleri ve `Service.DurationMinutes` değerini dikkate alarak çakışmayan uygun randevu saatlerini döndürür.

- **Parametreler:**
  - `date` (`string`, zorunlu — `YYYY-MM-DD`): Randevu istenen tarih.
  - `serviceId` (`int`, zorunlu): Talep edilen hizmetin kimliği.
  - `veterinarianId` (`int?`, opsiyonel): Belirli bir hekim seçilmek istenirse hekim kimliği; boş bırakılırsa o hizmeti verebilen tüm aktif hekimler için müsait saatler listelenir.
- **İş Kuralları:** Geçmiş tarihler için açıklayıcı hata döner; mevcut `Pending` ve `Approved` randevuların kapsadığı aralıkları otomatik olarak dışlar.
- **Örnek Çıktı:**
  ```json
  {
    "date": "2026-12-18",
    "serviceName": "Genel Muayene",
    "durationMinutes": 30,
    "veterinarians": [
      {
        "veterinarianId": 2,
        "veterinarianName": "Dr. Selin Demir",
        "availableSlots": ["09:00", "09:30", "11:00", "14:00", "14:30"]
      }
    ]
  }
  ```

---

#### Araç 2: `asi_takvimi` (Salt Okunur — Kullanıcıya Özel Yetki Kapsamlı)
Oturum açmış kullanıcının evcil hayvanlarına ait aşı geçmişini ve yaklaşan/gecikmiş aşı dozlarını (`NextDueDate`) listeler.

- **Parametreler:**
  - `petId` (`int?`, opsiyonel): Belirli bir evcil hayvan için filtreleme. Boş bırakılırsa oturum açmış üyenin tüm evcil hayvanları için sonuç döner.
  - `withinDays` (`int`, opsiyonel, varsayılan `30`): Önümüzdeki kaç gün içindeki yaklaşan aşıların vurgulanacağını belirler.
- **Yetki ve IDOR Koruması:** `petId` gönderildiğinde servis katmanı `Pet.OwnerId == currentUserId` kontrolünü uygular; başka bir üyeye ait `petId` verilirse veri sızdırmadan `"Evcil hayvan bulunamadı veya bu kayda erişim yetkiniz yok."` hatası döndürülür.
- **Örnek Çıktı:**
  ```json
  {
    "ownerScoped": true,
    "withinDays": 30,
    "records": [
      {
        "petId": 4,
        "petName": "Pati",
        "vaccineName": "Kuduz Aşısı",
        "administeredDate": "2025-12-22",
        "nextDueDate": "2026-12-22",
        "status": "Upcoming",
        "daysRemaining": 9
      }
    ]
  }
  ```

---

#### Araç 3: `randevu_olustur` (**Veri Yazan Araç** — Kullanıcıya Özel Yetki Kapsamlı)
Oturum açmış hayvan sahibi adına veritabanında gerçek bir randevu kaydı (`Appointment`) oluşturur.

- **Parametreler:**
  - `petId` (`int`, zorunlu): Randevu alınacak evcil hayvanın kimliği (aktif kullanıcıya ait olmalıdır).
  - `veterinarianId` (`int`, zorunlu): Seçilen veteriner hekim kimliği.
  - `serviceId` (`int`, zorunlu): Seçilen hizmet kimliği.
  - `startDateTime` (`string`, zorunlu — ISO 8601 `YYYY-MM-DDTHH:mm:ss`): Randevu başlangıç tarih ve saati.
  - `ownerNotes` (`string?`, opsiyonel): Hayvan sahibinin ek şikâyet/notu.
- **Yetki ve İş Kuralları:**
  - Aktif kullanıcının `Üye` (veya `Admin`) rolünde olduğu doğrulanır; `OwnerId` kesinlikle aktif oturumdan atanır.
  - `Pet.OwnerId == currentUserId` kontrolü ile başka üyenin hayvanı adına randevu açılması engellenir.
  - Ortak `IAppointmentService.CreateAppointmentAsync(...)` üzerinden hizmet süresi, çalışma saati, veteriner müsaitliği ve çakışma kontrolleri çalıştırılır.
  - Başarılı kayıt `Status = Pending` (Bekliyor) ve `TotalPrice = Service.Price` ile veritabanına yazılır.
- **Örnek Çıktı:**
  ```json
  {
    "success": true,
    "appointmentId": 108,
    "petName": "Pati",
    "veterinarianName": "Dr. Selin Demir",
    "serviceName": "Genel Muayene",
    "startDateTime": "2026-12-18T11:00:00",
    "endDateTime": "2026-12-18T11:30:00",
    "status": "Pending",
    "totalPrice": 650.00,
    "message": "Randevunuz oluşturuldu ve veteriner onayı bekliyor."
  }
  ```

### 4.3. Örnek Uçtan Uca MCP Etkileşim Akışı

```mermaid
sequenceDiagram
    actor User as Hayvan Sahibi (Üye)
    participant AI as Yapay Zekâ Asistanı (MCP İstemcisi)
    participant MCP as MCP Sunucusu (/mcp)
    participant Svc as Ortak Servis Katmanı
    participant DB as Veritabanı (EF Core)

    User->>AI: "Pati'nin yaklaşan aşısı var mı? Varsa Cuma günü uygun bir saate randevu al."
    AI->>MCP: Tool: asi_takvimi(withinDays: 30) [Auth Token]
    MCP->>Svc: GetVaccinationScheduleAsync(currentUserId, withinDays: 30)
    Svc->>DB: SELECT VaccinationRecords WHERE Pet.OwnerId == currentUserId
    DB-->>Svc: Pati - Kuduz Aşısı (9 gün kaldı)
    Svc-->>MCP: VaccinationScheduleDto
    MCP-->>AI: JSON Sonuç

    AI->>MCP: Tool: uygun_saatler(date: "2026-12-18", serviceId: 2) [Auth Token]
    MCP->>Svc: GetAvailableSlotsAsync("2026-12-18", serviceId: 2)
    Svc->>DB: VetAvailability & Active Appointments Sorgusu
    DB-->>Svc: Müsait Slotlar (11:00, 14:30)
    Svc-->>MCP: AvailableSlotsDto
    MCP-->>AI: JSON Sonuç

    AI->>MCP: Tool: randevu_olustur(petId: 4, vetId: 2, serviceId: 2, start: "2026-12-18T11:00:00")
    MCP->>Svc: CreateAppointmentAsync(currentUserId, request)
    Svc->>DB: Sahiplik + Müsaitlik + Çakışma Kontrolü & INSERT (Status = Pending)
    DB-->>Svc: AppointmentId = 108
    Svc-->>MCP: AppointmentResponseDto
    MCP-->>AI: Randevu Oluşturuldu (Pending)
    AI-->>User: "Pati'nin Kuduz Aşısı 9 gün sonra. 18 Aralık 11:00'e Dr. Selin Demir için randevu oluşturdum (Durum: Bekliyor)."
```
