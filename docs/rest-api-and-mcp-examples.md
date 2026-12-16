# REST API DTO Örnekleri ve MCP Araç Çağrı Senaryoları

Bu doküman, **Veteriner Kliniği Randevu ve Hasta Takip Sistemi** için REST API uçlarının LINQ filtreli örneklerini, Entity yerine DTO kullanımını gösteren JSON istek/yanıt gövdelerini ve **`ModelContextProtocol.AspNetCore`** ile geliştirilen MCP sunucusunun araç çağrı senaryolarını içerir.

İlgili dokümanlar: [`docs/database-schema.md`](./database-schema.md) · [`docs/architecture-and-api.md`](./architecture-and-api.md) · [`docs/appointment-and-mcp-rules.md`](./appointment-and-mcp-rules.md)

---

## 1. REST API Uçları ve DTO Örnekleri

Tüm REST API uçları EF Core Entity sınıflarını (`ApplicationUser`, `Pet`, `Appointment` vb.) doğrudan serileştirmez; bunun yerine yalnızca gerekli alanları taşıyan **Request/Response DTO** sınıflarını kullanır. Böylece `PasswordHash`, `SecurityStamp`, `ConcurrencyStamp` gibi hassas Identity alanlarının ve döngüsel navigation property'lerin (`Pet -> Appointments -> Pet`) dışarı sızması engellenir.

---

### 1.1. Belirli Tarihte ve Hizmet İçin Uygun Hekimleri Getirme

- **Uç Nokta:** `GET /api/veterinarians/available?date=2026-12-18&serviceId=1`
- **Yetki:** Oturumlu kullanıcılar (`Üye`, `Veteriner`, `Admin`)
- **LINQ Filtreleme Özeti:** Seçilen hizmet aktif olmalı (`Service.IsActive`), hekim aktif ve bu hizmeti verebiliyor olmalı (`VeterinarianServices`), randevu gününde aktif bir `VetAvailability` dilimine sahip olmalı ve `Service.DurationMinutes` sığacak biçimde `Pending`/`Approved` randevularla çakışmayan en az bir boş zaman aralığı bulunmalıdır.

```csharp
var availableVets = await _context.Veterinarians
    .AsNoTracking()
    .Where(v => v.IsActive &&
                v.Services.Any(s => s.Id == serviceId && s.IsActive) &&
                v.Availabilities.Any(av => av.DayOfWeek == targetDayOfWeek && av.IsAvailable))
    .Select(v => new AvailableVeterinarianDto
    {
        VeterinarianId = v.Id,
        FullName = v.FullName,
        Specialization = v.Specialization,
        ClinicName = v.Clinic.Name,
        AvailableSlots = CalculateFreeSlots(v.Availabilities, v.Appointments, date, service.DurationMinutes)
    })
    .Where(dto => dto.AvailableSlots.Any())
    .ToListAsync();
```

#### Başarılı Yanıt — `200 OK` (`AvailableVeterinariansResponseDto`)
```json
{
  "date": "2026-12-18",
  "service": {
    "serviceId": 1,
    "name": "Genel Muayene",
    "durationMinutes": 30,
    "price": 650.00
  },
  "veterinarians": [
    {
      "veterinarianId": 2,
      "fullName": "Dr. Selin Demir",
      "specialization": "Dahiliye",
      "clinicName": "Pati Dostu Veteriner Kliniği",
      "availableSlots": ["09:00", "09:30", "11:00", "14:00", "14:30"]
    },
    {
      "veterinarianId": 5,
      "fullName": "Dr. Kerem Aydın",
      "specialization": "Cerrahi",
      "clinicName": "Pati Dostu Veteriner Kliniği",
      "availableSlots": ["10:00", "13:30", "15:00"]
    }
  ]
}
```
> **DTO Notu:** `Veterinarian` entity'sindeki `UserId`, `LicenseNumber` ve `ApplicationUser` navigation property'si yanıta dâhil edilmez; yalnızca istemcinin randevu seçim ekranında ihtiyaç duyduğu alanlar döndürülür.

#### Hatalı İstek — `400 Bad Request` (`ProblemDetails`)
Geçmiş tarih gönderildiğinde veya zorunlu parametre eksik/geçersiz olduğunda (`GET /api/veterinarians/available?date=2025-01-01&serviceId=1`):
```json
{
  "type": "https://httpstatuses.com/400",
  "title": "Geçersiz sorgu parametresi",
  "status": 400,
  "detail": "Geçmiş bir tarih için uygun veteriner hekim sorgulanamaz. Lütfen bugün veya ileri bir tarih seçiniz.",
  "instance": "/api/veterinarians/available"
}
```

---

### 1.2. Evcil Hayvanın Aşı Geçmişi ve Yaklaşan Aşıları

- **Uç Nokta:** `GET /api/pets/{petId}/vaccinations?upcomingDays=30`
- **Yetki:** `Üye` (yalnızca kendi `Pet` kaydı — IDOR korumalı), `Veteriner`, `Admin`
- **Sahiplik ve LINQ Filtresi:** `Üye` rolündeki kullanıcı için sorgu `p.Id == petId && p.OwnerId == currentUserId` koşuluyla sınırlandırılır. Aşılar `NextDueDate` alanına göre **Geçmiş (`Completed`)**, **Yaklaşan (`Upcoming`)** ve **Gecikmiş (`Overdue`)** olarak projeksiyonla DTO'ya dönüştürülür.

#### Başarılı Yanıt — `200 OK` (`PetVaccinationHistoryDto`)
```json
{
  "petId": 4,
  "petName": "Pati",
  "species": "Kedi",
  "breed": "British Shorthair",
  "upcomingThresholdDays": 30,
  "pastVaccinations": [
    {
      "recordId": 19,
      "vaccineName": "Karma Aşı (FVRCP)",
      "batchNumber": "TR-2026-8812",
      "administeredDate": "2026-06-15",
      "nextDueDate": "2027-06-15",
      "veterinarianName": "Dr. Selin Demir",
      "notes": "Yan etki gözlenmedi."
    }
  ],
  "upcomingVaccinations": [
    {
      "recordId": 24,
      "vaccineName": "Kuduz Aşısı",
      "administeredDate": "2025-12-26",
      "nextDueDate": "2026-12-26",
      "daysRemaining": 10,
      "status": "Upcoming",
      "veterinarianName": "Dr. Selin Demir"
    }
  ]
}
```
> **DTO Notu:** `Pet.OwnerId`, `Pet.Owner` (`ApplicationUser`) ve `VaccinationRecord.Pet` gibi entity referansları JSON çıktısında yer almaz.

#### Kayıt Bulunamadı / Başka Üyeye Ait Kayıt — `404 Not Found` (`ProblemDetails`)
Geçersiz `petId` gönderildiğinde veya bir üye URL'deki `petId`'yi değiştirerek başka bir üyenin evcil hayvanına erişmeye çalıştığında (`GET /api/pets/99/vaccinations`):
```json
{
  "type": "https://httpstatuses.com/404",
  "title": "Evcil hayvan bulunamadı",
  "status": 404,
  "detail": "İstenen evcil hayvan kaydı bulunamadı veya bu kaydı görüntüleme yetkiniz yok.",
  "instance": "/api/pets/99/vaccinations"
}
```

---

### 1.3. Hizmet Türüne Göre Randevu Sayısı ve Ciro Raporu

- **Uç Nokta:** `GET /api/reports/revenue-by-service?from=2026-12-01&to=2026-12-31`
- **Yetki:** `Admin`, `Veteriner` (`Üye` erişmeye çalışırsa `403 Forbidden`)
- **LINQ `GroupBy` / `Count` / `Sum` Sorgusu:**

```csharp
var serviceStats = await _context.Appointments
    .AsNoTracking()
    .Where(a => a.StartDateTime >= fromDate &&
                a.StartDateTime <= toDate &&
                (a.Status == AppointmentStatus.Approved || a.Status == AppointmentStatus.Completed))
    .GroupBy(a => new { a.ServiceId, a.Service.Name })
    .Select(g => new ServiceRevenueItemDto
    {
        ServiceId = g.Key.ServiceId,
        ServiceName = g.Key.Name,
        AppointmentCount = g.Count(),
        CompletedCount = g.Count(x => x.Status == AppointmentStatus.Completed),
        TotalRevenue = g.Sum(x => x.TotalPrice)
    })
    .OrderByDescending(x => x.TotalRevenue)
    .ToListAsync();
```

#### Başarılı Yanıt — `200 OK` (`ServiceRevenueReportDto`)
```json
{
  "from": "2026-12-01",
  "to": "2026-12-31",
  "totalAppointments": 42,
  "grandTotalRevenue": 33400.00,
  "currency": "TRY",
  "services": [
    {
      "serviceId": 1,
      "serviceName": "Genel Muayene",
      "appointmentCount": 20,
      "completedCount": 16,
      "totalRevenue": 13000.00
    },
    {
      "serviceId": 2,
      "serviceName": "Karma ve Kuduz Aşısı",
      "appointmentCount": 14,
      "completedCount": 12,
      "totalRevenue": 8400.00
    },
    {
      "serviceId": 3,
      "serviceName": "Kısırlaştırma Operasyonu",
      "appointmentCount": 8,
      "completedCount": 7,
      "totalRevenue": 12000.00
    }
  ]
}
```

---

### 1.4. Randevu Oluşturma İstek ve Yanıt DTO Örneği (`POST /api/appointments`)

İstemcinin gönderdiği **Request DTO** ile veritabanına yazılan **Entity** ayrıştırılarak `OwnerId`, `EndDateTime`, `Status` ve `TotalPrice` alanlarının dışarıdan manipüle edilmesi (over-posting) önlenir.

#### İstek Gövdesi (`CreateAppointmentRequestDto`)
```json
{
  "petId": 4,
  "veterinarianId": 2,
  "serviceId": 1,
  "startDateTime": "2026-12-18T11:00:00",
  "ownerNotes": "Yıllık rutin kontrol ve hafif öksürük şikâyeti."
}
```

#### Başarılı Yanıt — `201 Created` (`AppointmentDetailDto`)
`Location: /api/appointments/108`
```json
{
  "appointmentId": 108,
  "petId": 4,
  "petName": "Pati",
  "veterinarianId": 2,
  "veterinarianName": "Dr. Selin Demir",
  "serviceId": 1,
  "serviceName": "Genel Muayene",
  "durationMinutes": 30,
  "startDateTime": "2026-12-18T11:00:00",
  "endDateTime": "2026-12-18T11:30:00",
  "status": "Bekliyor",
  "totalPrice": 650.00,
  "ownerNotes": "Yıllık rutin kontrol ve hafif öksürük şikâyeti."
}
```

---

## 2. MCP Sunucusu Araç Çağrı Örnekleri (`ModelContextProtocol.AspNetCore`)

MCP sunucusu (`ModelContextProtocol.AspNetCore`), MVC ve REST API ile **aynı ortak servis katmanını** (`IAppointmentService`, `IVaccinationService`) kullanır. Tüm araç çağrıları kimliği doğrulanmış oturum üzerinden yürütülür; kullanıcıya özel araçlar (`asi_takvimi`, `randevu_olustur`) aktif kullanıcının kimliğini (`ClaimTypes.NameIdentifier`) sunucu tarafında çözerek yalnızca ilgili kullanıcıya ait verilerle işlem yapar.

---

### 2.1. `uygun_saatler(hizmetId, tarih)`

Seçilen hizmetin süresini (`DurationMinutes`), klinik çalışma saatlerini, veterinerlerin `VetAvailability` dilimlerini ve mevcut `Pending`/`Approved` randevularını dikkate alarak çakışmayan uygun saat dilimlerini döndürür.

- **Araç İmzası:** `uygun_saatler(int hizmetId, string tarih)` (`tarih`: `YYYY-MM-DD`)
- **Ortak Servis Metodu:** `IAppointmentService.GetAvailableSlotsAsync(date, serviceId)`

#### Örnek Çağrı (MCP JSON-RPC `tools/call`)
```json
{
  "jsonrpc": "2.0",
  "id": 1,
  "method": "tools/call",
  "params": {
    "name": "uygun_saatler",
    "arguments": {
      "hizmetId": 1,
      "tarih": "2026-12-18"
    }
  }
}
```

#### Örnek Dönüş
```json
{
  "jsonrpc": "2.0",
  "id": 1,
  "result": {
    "content": [
      {
        "type": "text",
        "text": "{\"tarih\":\"2026-12-18\",\"hizmetAdi\":\"Genel Muayene\",\"sureDakika\":30,\"ucret\":650.0,\"hekimler\":[{\"veterinarianId\":2,\"hekimAdi\":\"Dr. Selin Demir\",\"uygunSaatler\":[\"09:00\",\"09:30\",\"11:00\",\"14:00\"]},{\"veterinarianId\":5,\"hekimAdi\":\"Dr. Kerem Aydın\",\"uygunSaatler\":[\"10:00\",\"13:30\"]}]}"
      }
    ],
    "isError": false
  }
}
```

---

### 2.2. `asi_takvimi(hayvanAdi)`

Oturum açmış üyenin yalnızca **kendi evcil hayvanları** arasından `hayvanAdi` ile eşleşen kaydın geçmiş ve yaklaşan aşı takvimini döndürür. Başka bir üyeye ait aynı isimdeki hayvanlar sorguya dâhil edilmez.

- **Araç İmzası:** `asi_takvimi(string hayvanAdi)`
- **Ortak Servis Metodu:** `IVaccinationService.GetVaccinationScheduleByPetNameAsync(currentUserId, hayvanAdi)`

#### Örnek Çağrı (MCP JSON-RPC `tools/call`)
```json
{
  "jsonrpc": "2.0",
  "id": 2,
  "method": "tools/call",
  "params": {
    "name": "asi_takvimi",
    "arguments": {
      "hayvanAdi": "Pati"
    }
  }
}
```

#### Örnek Dönüş (Başarılı — Kullanıcıya Özel Kapsam)
```json
{
  "jsonrpc": "2.0",
  "id": 2,
  "result": {
    "content": [
      {
        "type": "text",
        "text": "{\"petId\":4,\"hayvanAdi\":\"Pati\",\"tur\":\"Kedi\",\"yaklasanAsilar\":[{\"asiAdi\":\"Kuduz Aşısı\",\"sonrakiDozTarihi\":\"2026-12-26\",\"kalanGun\":10}],\"gecmisAsilar\":[{\"asiAdi\":\"Karma Aşı (FVRCP)\",\"uygulamaTarihi\":\"2026-06-15\",\"sonrakiDozTarihi\":\"2027-06-15\"}]}"
      }
    ],
    "isError": false
  }
}
```

#### Örnek Dönüş (Başka Üyeye Ait / Bulunamayan Hayvan)
```json
{
  "jsonrpc": "2.0",
  "id": 3,
  "method": "tools/call",
  "params": {
    "name": "asi_takvimi",
    "arguments": {
      "hayvanAdi": "Karabas"
    }
  }
}
```
```json
{
  "jsonrpc": "2.0",
  "id": 3,
  "result": {
    "content": [
      {
        "type": "text",
        "text": "Hesabınıza kayıtlı 'Karabas' adında bir evcil hayvan bulunamadı."
      }
    ],
    "isError": true
  }
}
```

---

### 2.3. `randevu_olustur(...)` *(Veri Yazan Araç)*

Oturum açmış üye adına veritabanına yeni bir `Appointment` kaydı yazar. Ortak servis katmanı üzerinden hem **sahiplik/yetki kontrolünü** (`Pet.OwnerId == currentUserId`) hem de **hizmet süresi dâhil çakışma ve çalışma saati kontrollerini** uygular; geçerli talebi `"Bekliyor"` (`Pending`) durumunda kaydeder.

- **Araç İmzası:** `randevu_olustur(int petId, int veterinarianId, int serviceId, string startDateTime, string? ownerNotes = null)`
- **Ortak Servis Metodu:** `IAppointmentService.CreateAppointmentAsync(currentUserId, request)`

#### Senaryo A — Başarılı Randevu Oluşturma (`"Bekliyor"` Durumu)
```json
{
  "jsonrpc": "2.0",
  "id": 4,
  "method": "tools/call",
  "params": {
    "name": "randevu_olustur",
    "arguments": {
      "petId": 4,
      "veterinarianId": 2,
      "serviceId": 1,
      "startDateTime": "2026-12-18T11:00:00",
      "ownerNotes": "Kuduz aşısı öncesi genel kontrol"
    }
  }
}
```
```json
{
  "jsonrpc": "2.0",
  "id": 4,
  "result": {
    "content": [
      {
        "type": "text",
        "text": "{\"basarili\":true,\"appointmentId\":109,\"hayvanAdi\":\"Pati\",\"hekimAdi\":\"Dr. Selin Demir\",\"hizmetAdi\":\"Genel Muayene\",\"baslangic\":\"2026-12-18T11:00:00\",\"bitis\":\"2026-12-18T11:30:00\",\"durum\":\"Bekliyor\",\"ucret\":650.0,\"mesaj\":\"Randevunuz oluşturuldu ve veteriner hekim onayı bekliyor.\"}"
      }
    ],
    "isError": false
  }
}
```

#### Senaryo B — Çakışma Kontrolü Nedeniyle Reddedilme
Aynı hekimin `11:00–11:30` aralığı doluyken `11:15` için yeni talep geldiğinde:
```json
{
  "jsonrpc": "2.0",
  "id": 5,
  "method": "tools/call",
  "params": {
    "name": "randevu_olustur",
    "arguments": {
      "petId": 4,
      "veterinarianId": 2,
      "serviceId": 1,
      "startDateTime": "2026-12-18T11:15:00"
    }
  }
}
```
```json
{
  "jsonrpc": "2.0",
  "id": 5,
  "result": {
    "content": [
      {
        "type": "text",
        "text": "Randevu oluşturulamadı: Dr. Selin Demir 2026-12-18 11:00 - 11:30 saatleri arasında başka bir randevuya sahiptir. Lütfen 'uygun_saatler' aracı ile boş bir saat seçiniz."
      }
    ],
    "isError": true
  }
}
```

#### Senaryo C — Yetki / IDOR İhlali (Başka Üyenin `petId` Değeri)
Oturum açmış üye kendi hayvanı olmayan `petId: 99` için randevu açmaya çalıştığında:
```json
{
  "jsonrpc": "2.0",
  "id": 6,
  "method": "tools/call",
  "params": {
    "name": "randevu_olustur",
    "arguments": {
      "petId": 99,
      "veterinarianId": 2,
      "serviceId": 1,
      "startDateTime": "2026-12-18T14:00:00"
    }
  }
}
```
```json
{
  "jsonrpc": "2.0",
  "id": 6,
  "result": {
    "content": [
      {
        "type": "text",
        "text": "Yetkisiz işlem: Yalnızca kendi hesabınıza kayıtlı evcil hayvanlar için randevu oluşturabilirsiniz."
      }
    ],
    "isError": true
  }
}
```

---

### 2.4. MCP Inspector / İstemci Üzerinden Örnek Test Senaryosu

MCP sunucusu geliştirme ve doğrulama aşamasında **MCP Inspector** (`npx @modelcontextprotocol/inspector`) veya MCP uyumlu bir yapay zekâ istemcisi üzerinden aşağıdaki sırayla test edilir:

1. **Bağlantı ve Kimlik Doğrulama:**
   - Transport: `Streamable HTTP` (veya `SSE`) — URL: `https://localhost:7142/mcp`
   - Header: `Authorization: Bearer <uye-jwt-token>` (veya kimliği doğrulanmış oturum çerezi). Token olmadan istek gönderildiğinde sunucu `401 Unauthorized` döner.
2. **Araç Keşfi (`tools/list`):**
   - Inspector üzerinden **List Tools** seçildiğinde sunucu `uygun_saatler`, `asi_takvimi` ve `randevu_olustur` araçlarını açıklamaları ve JSON şemalarıyla listeler.
3. **Adım 1 — Aşı Kontrolü:**
   - `asi_takvimi` aracına `{ "hayvanAdi": "Pati" }` gönderilir → Kuduz aşısına 10 gün kaldığı görülür.
4. **Adım 2 — Müsait Saat Sorgusu:**
   - `uygun_saatler` aracına `{ "hizmetId": 1, "tarih": "2026-12-18" }` gönderilir → `Dr. Selin Demir` için `11:00` ve `14:00` slotlarının boş olduğu doğrulanır.
5. **Adım 3 — Veri Yazma ve Doğrulama:**
   - `randevu_olustur` aracına `{ "petId": 4, "veterinarianId": 2, "serviceId": 1, "startDateTime": "2026-12-18T11:00:00" }` gönderilir → `appointmentId: 109` ve `durum: "Bekliyor"` döner.
   - Hemen ardından MVC **"Randevularım"** sayfasında veya `GET /api/appointments` ucunda `109` numaralı randevunun `"Bekliyor"` durumunda göründüğü ve `uygun_saatler` tekrar çağrıldığında `11:00` slotunun artık listeden düştüğü teyit edilir.
6. **Adım 4 — Negatif Güvenlik Testi (IDOR & Çakışma):**
   - Aynı saat için `randevu_olustur` tekrar çağrıldığında çakışma hatası (`isError: true`) alınır.
   - Başka bir üyeye ait `petId` ile çağrı yapıldığında yetki hatası (`isError: true`) alınarak veritabanına kayıt atılmadığı doğrulanır.
