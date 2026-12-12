# Veritabanı Şeması ve ER Diyagramı

Bu doküman, **Veteriner Kliniği Randevu ve Hasta Takip Sistemi** (ASP.NET Core MVC .NET 10 LTS, Entity Framework Core Code First & ASP.NET Core Identity) için tasarlanan ilişkisel veritabanı modelini, varlık-ilişki (ER) diyagramını, tablo tanımlarını ve temel veri bütünlüğü kurallarını içerir.

## 1. Varlık-İlişki (ER) Diyagramı

```mermaid
erDiagram
    ApplicationUser {
        string Id PK "ASP.NET Identity UserId (GUID)"
        string UserName UK "Kullanıcı adı"
        string Email UK "E-posta adresi"
        string PhoneNumber "Telefon numarası"
        string FullName "Ad Soyad"
        string Address "Açık adres (opsiyonel)"
        datetime CreatedAt "Kayıt tarihi"
    }

    Clinic {
        int Id PK "Klinik kimliği"
        string Name "Klinik adı"
        string Address "Klinik adresi"
        string PhoneNumber "Klinik telefonu"
        string Email "İletişim e-postası"
        time OpeningTime "Açılış saati"
        time ClosingTime "Kapanış saati"
        string WorkingDays "Çalışma günleri (ör. Pzt-Cmt)"
        boolean IsActive "Aktiflik durumu"
    }

    Service {
        int Id PK "Hizmet kimliği"
        int ClinicId FK "Bağlı olduğu klinik"
        string Name "Hizmet adı (Muayene, Aşı vb.)"
        string Description "Hizmet açıklaması"
        int DurationMinutes "Hizmet süresi (dakika)"
        decimal Price "Hizmet ücreti"
        boolean IsActive "Aktiflik durumu"
    }

    Veterinarian {
        int Id PK "Veteriner kimliği"
        int ClinicId FK "Çalıştığı klinik"
        string UserId FK "İlişkili ApplicationUser (Unique, opsiyonel)"
        string FullName "Veteriner ad soyad"
        string Specialization "Uzmanlık alanı"
        string LicenseNumber UK "Diploma / ruhsat numarası"
        string Biography "Hekim özgeçmişi"
        boolean IsActive "Aktiflik durumu"
    }

    VetAvailability {
        int Id PK "Müsaitlik kaydı kimliği"
        int VeterinarianId FK "İlgili veteriner hekim"
        int DayOfWeek "Haftanın günü (0=Pazar..6=Cumartesi)"
        time StartTime "Müsaitlik başlangıç saati"
        time EndTime "Müsaitlik bitiş saati"
        boolean IsAvailable "Müsaitlik aktif mi"
    }

    Pet {
        int Id PK "Evcil hayvan kimliği"
        string OwnerId FK "Hayvan sahibi (ApplicationUser.Id)"
        string Name "Hayvanın adı"
        string Species "Tür (Kedi, Köpek, Kuş vb.)"
        string Breed "Irk"
        date DateOfBirth "Doğum tarihi"
        string Gender "Cinsiyet"
        decimal WeightKg "Ağırlık (kg)"
        string MicrochipNumber UK "Mikroçip numarası (opsiyonel)"
        string MedicalNotes "Alerji ve genel sağlık notları"
        datetime CreatedAt "Kayıt tarihi"
    }

    VaccinationRecord {
        int Id PK "Aşı kaydı kimliği"
        int PetId FK "Aşılanan evcil hayvan"
        int VeterinarianId FK "Uygulayan hekim (opsiyonel)"
        string VaccineName "Aşı adı (Kuduz, Karma vb.)"
        string BatchNumber "Seri / lot numarası"
        datetime AdministeredDate "Uygulama tarihi"
        datetime NextDueDate "Sonraki doz tarihi"
        string Notes "Aşı ve reaksiyon notları"
    }

    Appointment {
        int Id PK "Randevu kimliği"
        string OwnerId FK "Randevuyu alan üye (ApplicationUser.Id)"
        int PetId FK "Randevu alınan evcil hayvan"
        int VeterinarianId FK "Seçilen veteriner hekim"
        int ServiceId FK "Seçilen hizmet"
        datetime StartDateTime "Randevu başlangıç tarih/saati"
        datetime EndDateTime "Randevu bitiş tarih/saati"
        string Status "Pending, Approved, Rejected, Cancelled, Completed"
        decimal TotalPrice "Randevu anındaki hizmet ücreti"
        string OwnerNotes "Hayvan sahibinin şikayet/notu"
        string ExaminationNotes "Veteriner muayene notları"
        datetime CreatedAt "Oluşturulma tarihi"
    }

    Clinic ||--o{ Service : "sunar"
    Clinic ||--o{ Veterinarian : "istihdam eder"
    ApplicationUser |o--o| Veterinarian : "hekim hesabi"
    ApplicationUser ||--o{ Pet : "sahiptir"
    ApplicationUser ||--o{ Appointment : "olusturur"
    Veterinarian }o--o{ Service : "verebilir"
    Veterinarian ||--o{ VetAvailability : "calisma saatleri"
    Veterinarian ||--o{ Appointment : "atanir"
    Veterinarian |o--o{ VaccinationRecord : "uygular"
    Pet ||--o{ VaccinationRecord : "asi gecmisi"
    Pet ||--o{ Appointment : "randevulari"
    Service ||--o{ Appointment : "kapsar"
```

---

## 2. Tablo Açıklamaları

### `ApplicationUser`
ASP.NET Core Identity `IdentityUser` sınıfından türetilen kullanıcı tablosudur. Sistemdeki `Admin`, `Veteriner` ve `Üye` (hayvan sahibi) rollerindeki tüm kullanıcıların kimlik ve profil bilgilerini tutar.

### `Clinic`
Veteriner kliniğinin temel iletişim bilgilerini, açık olduğu günleri ve günlük açılış/kapanış saatlerini barındırır. Sunulan hizmetler ve çalışan veterinerler klinik kaydına bağlanır.

### `Service`
Kliniğin sunduğu muayene, aşılama, kısırlaştırma, bakım vb. hizmetleri tanımlar. `DurationMinutes` alanı randevu bitiş saatinin hesaplanması ve çakışma kontrolünde; `Price` alanı ise ücretlendirmede kullanılır.

### `Veterinarian`
Klinikte görev yapan veteriner hekimlerin uzmanlık alanlarını, ruhsat bilgilerini ve biyografilerini saklar. Opsiyonel `UserId` yabancı anahtarı ile `Veteriner` rolündeki bir `ApplicationUser` hesabıyla bire-bir eşleşir.

### `VetAvailability`
Her veteriner hekimin haftanın hangi günlerinde, hangi saat aralıklarında randevu kabul edebileceğini tanımlar. Uygun randevu dilimlerinin hesaplanmasında (`uygun_saatler` aracı dâhil) temel kaynaktır.

### `Pet`
Hayvan sahiplerine (`ApplicationUser`) ait evcil hayvanların tür, ırk, doğum tarihi, kilo, mikroçip numarası ve genel sağlık notları gibi hasta kartı bilgilerini tutar.

### `VaccinationRecord`
Evcil hayvanlara uygulanan aşıların geçmişini ve bir sonraki doz tarihini (`NextDueDate`) kaydeder. Yaklaşan aşı takibi ve `asi_takvimi` MCP aracı bu tablo üzerinden sorgulama yapar.

### `Appointment`
Hayvan sahibi, evcil hayvan, veteriner hekim ve hizmet kayıtlarını bir araya getiren ana işlem tablosudur. Hizmet süresine göre hesaplanan `StartDateTime` ve `EndDateTime` aralığı üzerinden çakışma kontrolü yapılır; onay süreci `Status` (`Pending`, `Approved`, `Rejected`, `Cancelled`, `Completed`) alanı ile yönetilir.

---

## 3. Tablo İlişkileri

| Kaynak Tablo | Hedef Tablo | İlişki Türü | Yabancı Anahtar (FK) | Önerilen EF Core Silme Davranışı | Açıklama |
| :--- | :--- | :---: | :--- | :--- | :--- |
| `Clinic` | `Service` | `1 : N` | `Service.ClinicId` | `Restrict` | Bir klinik birden fazla hizmet sunar; her hizmet bir kliniğe aittir. |
| `Clinic` | `Veterinarian` | `1 : N` | `Veterinarian.ClinicId` | `Restrict` | Bir klinikte birden fazla veteriner hekim çalışabilir. |
| `ApplicationUser` | `Veterinarian` | `1 : 0..1` | `Veterinarian.UserId` (Unique) | `SetNull` | `Veteriner` rolündeki kullanıcı hesabı, ilgili hekim profiline bire-bir bağlanır. |
| `ApplicationUser` | `Pet` | `1 : N` | `Pet.OwnerId` | `Cascade` / `Restrict` | Bir hayvan sahibi birden fazla evcil hayvan kaydedebilir. |
| `ApplicationUser` | `Appointment` | `1 : N` | `Appointment.OwnerId` | `Restrict` | Bir üye birden fazla randevu oluşturabilir. |
| `Veterinarian` | `Service` | `M : N` | `VeterinarianService` *(EF Core ara tablo)* | `Cascade` | Bir veteriner birden fazla hizmet verebilir; bir hizmet birden fazla veteriner tarafından verilebilir. |
| `Veterinarian` | `VetAvailability` | `1 : N` | `VetAvailability.VeterinarianId` | `Cascade` | Bir veterinerin haftanın farklı gün/saatleri için birden fazla müsaitlik dilimi olabilir. |
| `Veterinarian` | `Appointment` | `1 : N` | `Appointment.VeterinarianId` | `Restrict` | Bir veterinere farklı zaman dilimlerinde birden fazla randevu atanabilir. |
| `Veterinarian` | `VaccinationRecord` | `0..1 : N` | `VaccinationRecord.VeterinarianId` | `SetNull` | Aşıyı uygulayan veteriner hekim kaydedilir (dış klinik kayıtları için boş bırakılabilir). |
| `Pet` | `VaccinationRecord` | `1 : N` | `VaccinationRecord.PetId` | `Cascade` | Her evcil hayvanın birden fazla aşı kaydı bulunabilir. |
| `Pet` | `Appointment` | `1 : N` | `Appointment.PetId` | `Restrict` | Bir evcil hayvan için geçmiş ve gelecek birden fazla randevu kaydı olabilir. |
| `Service` | `Appointment` | `1 : N` | `Appointment.ServiceId` | `Restrict` | Bir hizmet türü birden fazla randevuda seçilebilir. |

> **Not (`M : N` İlişkisi):** Entity Framework Core Code First yaklaşımında `Veterinarian` ve `Service` arasındaki çoka-çok ilişki için veritabanında otomatik olarak `(VeterinarianId, ServiceId)` bileşik birincil anahtarlı bir ara tablo (ör. `VeterinarianServices`) oluşturulur.

---

## 4. İş Kuralları ve Veri Bütünlüğü Kısıtları

1. **Randevu Çakışma Kontrolü:** Aynı `VeterinarianId` için `Pending` veya `Approved` durumundaki randevuların `[StartDateTime, EndDateTime)` aralıkları birbiriyle kesişemez (`YeniBaslangic < MevcutBitis && YeniBitis > MevcutBaslangic`).
2. **Hizmet Süresi ve Bitiş Saati:** `Appointment.EndDateTime`, seçilen `Service.DurationMinutes` değeri eklenerek sunucu tarafında hesaplanır (`EndDateTime = StartDateTime.AddMinutes(Service.DurationMinutes)`).
3. **Müsaitlik ve Klinik Çalışma Saatleri:** Randevu aralığı, ilgili kliniğin `[OpeningTime, ClosingTime]` saatleri ve seçilen veterinerin o güne ait aktif `VetAvailability` (`[StartTime, EndTime]`) dilimi içinde olmalıdır.
4. **Hekim-Hizmet Yetkinliği:** Randevu oluşturulurken seçilen `Veterinarian`, talep edilen `Service` hizmetini verebilen hekimler arasında yer almalıdır.
5. **Ücret Anlık Görüntüsü:** `Service.Price` ileride güncellense dahi geçmiş randevuların tutarlı kalması için randevu anındaki ücret `Appointment.TotalPrice` alanında saklanır.
6. **Sahiplik ve Yetkilendirme:** `Üye` rolündeki kullanıcılar yalnızca kendi `OwnerId` değerine bağlı `Pet`, `VaccinationRecord` ve `Appointment` kayıtlarını görüntüleyip yönetebilir. `Veteriner` rolündeki kullanıcılar kendilerine atanan randevuları onaylayabilir/reddedebilir ve muayene/aşı kayıtlarını girebilir.
7. **Önerilen Veritabanı İndeksleri:**
   - `Appointment (VeterinarianId, StartDateTime, EndDateTime)` — çakışma ve uygun saat sorguları için.
   - `Appointment (OwnerId, StartDateTime)` — üye randevu listeleme ekranı için.
   - `VaccinationRecord (PetId, NextDueDate)` — yaklaşan aşı takvimi ve `asi_takvimi` aracı için.
   - `VetAvailability (VeterinarianId, DayOfWeek)` — haftalık çalışma programı sorguları için.
