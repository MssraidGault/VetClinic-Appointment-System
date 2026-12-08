# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** b241210010
- **Adı Soyadı:** Mirsad Gültaş
- **Ders Grubu:** 1/A
- **GitHub Bağlantısı:** [[BURAYA REPO LİNKİNİ YAPIŞTIR]](https://github.com/MssraidGault/VetClinic-Appointment-System)

## Proje Hakkında
Bu proje, 2026-2027 Güz Dönemi Web Programlama dersi kapsamında **ASP.NET Core MVC (.NET 10 LTS)** kullanılarak geliştirilen bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.

Sistem; veteriner kliniklerinin sunduğu hizmetleri, veteriner hekimlerin uzmanlık alanlarını ve müsaitlik saatlerini, hayvan sahiplerinin evcil hayvan ve aşı kayıtlarını, çakışma kontrollü randevu süreçlerini ve bu iş kurallarını yapay zekâ asistanlarına sunan bir **MCP (Model Context Protocol)** sunucusunu içerir.

## Kullanılacak Teknolojiler
- **Backend:** ASP.NET Core MVC (.NET 10 LTS), C#
- **Veritabanı & ORM:** Entity Framework Core (Code First, Migration), LINQ, SQLite / PostgreSQL
- **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity (Admin, Veteriner, Üye rolleri)
- **Yapay Zekâ Entegrasyonu:** `ModelContextProtocol.AspNetCore` (MCP C# SDK)
- **Frontend:** Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

## Planlanan Modüller
1. **Klinik ve Hizmet Yönetimi:** Klinik çalışma saatleri, hizmet tanımları (muayene, aşı, kısırlaştırma vb.), süre ve ücret yönetimi.
2. **Veteriner Hekim Yönetimi:** Uzmanlık alanları, verilebilen hizmetler ve çalışma/müsaitlik saatleri.
3. **Hayvan Sahibi & Evcil Hayvan Takibi:** Çoklu evcil hayvan kaydı, aşı geçmişi ve yaklaşan doz takibi, muayene notları.
4. **Randevu Sistemi:** Hizmet süresi dahil çakışma kontrolü, Bekliyor / Onaylandı / Reddedildi onay akışı.
5. **REST API & Raporlama:** DTO tabanlı, LINQ filtreli raporlama ve listeleme uçları.
6. **MCP Sunucusu:** MVC ve REST API ile ortak servis katmanını kullanan, yetkilendirme korumalı araçlar (`uygun_saatler`, `asi_takvimi`, `randevu_olustur`).

## Veritabanı Modeli (ER Diyagramı)
> Geliştirme tamamlandığında eklenecektir.

## Ekran Görüntüleri
> Geliştirme tamamlandığında eklenecektir.

## REST API Uçları ve Örnek İstek/Cevaplar
> Geliştirme tamamlandığında eklenecektir.

## MCP Araçları ve Kullanım Örnekleri
> Geliştirme tamamlandığında eklenecektir.
