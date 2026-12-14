# Randevu, Yetkilendirme ve MCP İş Kuralları

Bu doküman, **Veteriner Kliniği Randevu ve Hasta Takip Sistemi** içinde uygulanacak temel iş kurallarını, çakışma denetimlerini, yetkilendirme sınırlarını ve ortak servis/MCP çalışma ilkelerini maddeler hâlinde tanımlar.

İlgili dokümanlar: [`docs/database-schema.md`](./database-schema.md) · [`docs/architecture-and-api.md`](./architecture-and-api.md)

---

## 1. Randevu Çakışma Kontrolü

- **Bitiş Saati Hesabı (`DurationMinutes`):** Randevu bitiş saati istemciden alınmaz; seçilen hizmetin (`Service`) süresi başlangıç saatine eklenerek sunucu tarafında hesaplanır:
  - `EndDateTime = StartDateTime.AddMinutes(service.DurationMinutes)`
- **Geçmiş Tarih ve Aktiflik Kontrolü:**
  - `StartDateTime` şu anki tarih ve saatten önce olamaz.
  - Seçilen `Clinic`, `Service` ve `Veterinarian` kayıtlarının `IsActive == true` olması zorunludur.
  - Seçilen veteriner hekim, talep edilen hizmeti (`Service`) verebilen yetkin hekimler arasında bulunmalıdır.
- **Klinik Çalışma Saatleri Kontrolü:**
  - Randevunun hem `StartDateTime` hem de `EndDateTime` değerleri, kliniğin açık olduğu günler ve `[OpeningTime, ClosingTime]` saat aralığı içinde kalmalıdır.
- **Veteriner Müsaitlik Saatleri (`VetAvailability`) Kontrolü:**
  - Seçilen veteriner hekim için randevu gününe (`DayOfWeek`) ait `IsAvailable == true` olan bir `VetAvailability` kaydı bulunmalıdır.
  - Randevu aralığı bu müsaitlik diliminin dışına taşamaz: `availability.StartTime <= StartDateTime.TimeOfDay` ve `EndDateTime.TimeOfDay <= availability.EndTime`.
- **Aynı Hekim İçin Mevcut Randevularla Çakışma Kontrolü:**
  - Aynı `VeterinarianId` için zaman dilimini bloklayan `Pending` (*Bekliyor*) ve `Approved` (*Onaylandı*) durumundaki tüm mevcut randevular kontrol edilir.
  - `Rejected` (*Reddedildi*) ve `Cancelled` (*İptal Edildi*) durumundaki randevular zaman dilimini serbest bırakır, çakışma hesabına dâhil edilmez.
  - İki randevu `[yeniBaslangic, yeniBitis)` ve `[mevcutBaslangic, mevcutBitis)` aşağıdaki koşul sağlandığında çakışır:
    - `yeniBaslangic < mevcutBitis && yeniBitis > mevcutBaslangic`
  - Uç uca gelen randevular (ör. `10:00–10:30` ardından `10:30–11:00`) çakışma olarak değerlendirilmez.
- **Açıklayıcı Hata Mesajları:**
  - Çakışma veya saat kuralı ihlali olduğunda kayıt reddedilir ve kullanıcıya (MVC doğrulama özeti, REST API `400 Bad Request` / `ProblemDetails` veya MCP araç yanıtı olarak) anlaşılır bir mesaj döndürülür:
    - *Çakışma:* `"Seçilen veteriner hekim [HH:mm - HH:mm] saatleri arasında başka bir randevuya sahiptir. Lütfen farklı bir saat seçiniz."`
    - *Müsaitlik dışı:* `"Seçilen tarih ve saat (hizmet süresi dâhil) veteriner hekimin çalışma saatleri dışındadır."`
    - *Klinik kapalı:* `"Seçilen randevu aralığı kliniğin çalışma saatleri dışındadır."`

---

## 2. Randevu Onay Akışı

- **Başlangıç Durumu (`Bekliyor` / `Pending`):**
  - Üye tarafından MVC, REST API veya MCP üzerinden oluşturulan her yeni randevu otomatik olarak `"Bekliyor"` (`Pending`) durumunda kaydedilir; doğrudan onaylı açılmaz.
  - Randevu anındaki hizmet ücreti (`Service.Price`), ilerideki fiyat değişikliklerinden etkilenmemesi için `Appointment.TotalPrice` alanına kopyalanır.
- **Onaylama ve Reddetme (`Onaylandı` / `Reddedildi`):**
  - `"Bekliyor"` (`Pending`) durumundaki bir randevuyu yalnızca ilgili randevuya atanmış **Veteriner** veya **Admin** onaylayabilir (`Approved` / *Onaylandı*) ya da reddedebilir (`Rejected` / *Reddedildi*).
  - `Üye` rolündeki kullanıcılar randevu onaylama veya reddetme işlemi yapamaz; yalnızca randevu saatinden önce kendi randevularını iptal edebilir (`Cancelled` / *İptal Edildi*).
  - Reddedilen veya iptal edilen randevunun kapsadığı zaman dilimi diğer hastalar için yeniden müsait hâle gelir.
- **Randevunun Tamamlanması ve Muayene Notu (`ExaminationNotes`):**
  - Yalnızca `"Onaylandı"` (`Approved`) durumundaki randevular muayene sonrasında ilgili **Veteriner** (veya **Admin**) tarafından `"Tamamlandı"` (`Completed`) durumuna geçirilebilir.
  - Randevu tamamlanırken hekim tarafından muayene bulguları, teşhis ve öneriler `Appointment.ExaminationNotes` alanına kaydedilir.
  - Gerekli ise muayene sırasında yapılan aşılar için `VaccinationRecord` (uygulama tarihi ve sonraki doz tarihi `NextDueDate` ile) oluşturulur.
  - `"Tamamlandı"`, `"Reddedildi"` veya `"İptal Edildi"` durumundaki randevular üzerinde geriye dönük durum değişikliği yapılamaz.

---

## 3. Rol Bazlı Yetkilendirme ve IDOR Koruması

- **Sistem Rolleri (ASP.NET Core Identity):**
  - **`Admin`:** Klinik, hizmet, veteriner, müsaitlik, tüm hasta/aşı kayıtları, tüm randevular ve raporlama ekranları üzerinde tam yetkiye sahiptir.
  - **`Veteriner`:** Kendi müsaitlik saatlerini yönetebilir; kendisine atanan randevuları görüntüleyip onaylayabilir/reddedebilir, tamamlanan randevulara muayene notu (`ExaminationNotes`) ve aşı kaydı (`VaccinationRecord`) girebilir.
  - **`Üye` (Hayvan Sahibi):** Yalnızca kendi evcil hayvanlarını (`Pet`) yönetebilir, kendi hayvanlarının aşı takvimini görüntüleyebilir, kendi hayvanları için randevu oluşturabilir ve kendi randevularını takip/iptal edebilir.
- **IDOR (Insecure Direct Object Reference) Koruması:**
  - Üyenin tarayıcı adres çubuğundaki veya API/MCP isteğindeki kimliği değiştirerek (ör. `/Pets/Details/12`, `/Pets/Edit/12`, `/Appointments/Details/45`, `/api/pets/12`, `/api/appointments/45`) başka bir üyeye ait evcil hayvan, aşı kaydı veya randevuya erişmesi kesinlikle engellenir.
  - Aktif kullanıcı kimliği (`currentUserId`) hiçbir zaman istemciden gelen form alanından, query string'den veya JSON gövdesinden okunmaz; her zaman sunucu tarafında kimliği doğrulanmış oturumdan (`ClaimTypes.NameIdentifier`) alınır.
  - `Üye` rolü için tüm sorgular ve işlemler sahiplik koşuluyla sınırlandırılır (`Pet.OwnerId == currentUserId`, `Appointment.OwnerId == currentUserId`).
  - Randevu oluştururken gönderilen `PetId` değerinin gerçekten oturum açmış üyeye ait olduğu doğrulanır; başka bir üyenin hayvanı için randevu oluşturulamaz.
  - `Veteriner` rolündeki kullanıcı da URL'deki randevu `id` değerini değiştirerek başka bir hekime atanmış randevuyu onaylayamaz, reddedemez veya muayene notu giremez (`Appointment.Veterinarian.UserId == currentUserId`).
  - Yetkisiz bir kaynağa erişim denemesi yapıldığında veri içeriği dönülmez; `403 Forbidden` veya varlık bilgisini gizleyen `404 Not Found` yanıtı verilir.

---

## 4. Ortak Servis Katmanı ve MCP Kuralları

- **Tek İş Mantığı Katmanı (Shared Service Layer):**
  - **MVC Controller'lar**, **REST API Controller'lar** ve **MCP Sunucusu araçları** veritabanına (`ApplicationDbContext`) doğrudan erişmek yerine aynı servis arayüzlerini ve sınıflarını kullanır (`IAppointmentService`, `IVaccinationService`, `IPetService`, `IVeterinarianService` vb.).
  - Randevu çakışma hesabı, çalışma saati doğrulaması, durum geçiş kuralları ve sahiplik kontrolleri yalnızca servis katmanında tanımlanır; böylece tüm kanallarda birebir aynı iş kuralları garanti edilir.
- **MCP Araçlarının Ortak Servis Eşleşmesi:**
  - `uygun_saatler` → `IAppointmentService.GetAvailableSlotsAsync(date, serviceId, veterinarianId)` metodunu çağırır; hizmet süresi, `VetAvailability` ve aktif randevuları dikkate alarak yalnızca gerçekten boş olan saatleri döner.
  - `asi_takvimi` → `IVaccinationService.GetVaccinationScheduleAsync(currentUser, petId, withinDays)` metodunu çağırır; geçmiş ve yaklaşan (`NextDueDate`) aşı kayıtlarını döndürür.
  - `randevu_olustur` *(veri yazan araç)* → `IAppointmentService.CreateAppointmentAsync(currentUser, request)` metodunu çağırır; tüm çakışma, müsaitlik ve sahiplik kontrollerini çalıştırarak `"Bekliyor"` (`Pending`) durumunda yeni randevu oluşturur.
- **Kullanıcıya Özel Veri ve Yetki Kapsamı:**
  - MCP sunucusu kimlik doğrulaması zorunludur; anonim erişime kapalıdır.
  - MCP araçları dışarıdan `ownerId` veya `userId` parametresi kabul etmez; aktif kullanıcı bilgisi oturum/token üzerinden servis katmanına geçirilir.
  - `asi_takvimi` ve `randevu_olustur` araçları, `Üye` rolündeki kullanıcı için yalnızca o kullanıcıya ait `Pet` ve `Appointment` verileri üzerinde çalışır; başka kullanıcıların verilerini listelemez ve başka kullanıcıların hayvanları adına kayıt oluşturmaz.
  - Veri yazan `randevu_olustur` çağrıları, denetlenebilirlik amacıyla kullanıcı kimliği ve zaman damgasıyla loglanır.
