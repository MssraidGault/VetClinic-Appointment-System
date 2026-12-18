using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Models.Entities;
using VetClinicSystem.Services;

namespace VetClinicSystem.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var mcpTokenService = serviceProvider.GetRequiredService<McpTokenService>();

        // 1. Roller
        string[] roles = ["Admin", "Veteriner", "Uye"];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 2. Kullanıcılar (1 Admin + 3 Veteriner + 2 Üye)
        var adminUser = await EnsureUserAsync(
            userManager, mcpTokenService, "b241210010@sakarya.edu.tr", "sau", "Mirsad Gültaş", "Admin");

        var vetRecepUser = await EnsureUserAsync(
            userManager, mcpTokenService, "dr.recep@gultaslar.com.tr", "vet123", "Recep Gültaş", "Veteriner");

        var vetSenaUser = await EnsureUserAsync(
            userManager, mcpTokenService, "dr.sena@gultaslar.com.tr", "vet123", "Sena Ateş", "Veteriner");

        var vetHarunUser = await EnsureUserAsync(
            userManager, mcpTokenService, "dr.harun@gultaslar.com.tr", "vet123", "Harun Arslan", "Veteriner");

        var uyeKeremUser = await EnsureUserAsync(
            userManager, mcpTokenService, "kerem@gultaslar.com.tr", "uye123", "Kerem Aydın", "Uye");

        var uyeElifUser = await EnsureUserAsync(
            userManager, mcpTokenService, "elif@gultaslar.com.tr", "uye123", "Elif Şahin", "Uye");

        // 3. Klinik (Tek klinik)
        var clinic = await context.Clinics.OrderBy(c => c.Id).FirstOrDefaultAsync();
        if (clinic is null)
        {
            clinic = new Clinic
            {
                Name = "Gültaşlar Veteriner Kliniği",
                Address = "Arabacıalanı Mah. Mehmet Akif Ersoy Cad. No:18, Serdivan / Sakarya",
                Phone = "0264 538 54 08",
                Email = "marsadasra@gultaslar.com.tr",
                OpeningTime = new TimeSpan(9, 30, 0),
                ClosingTime = new TimeSpan(19, 0, 0),
                WorkingDays = "Pazartesi - Cuma",
                Description = "Serdivan merkezde kedi, köpek, DAVUK ve egzotik dostlarınız için koruyucu hekimlik, cerrahi, dijital takip ve randevulu klinik hizmetleri."
            };
            context.Clinics.Add(clinic);
            await context.SaveChangesAsync();
        }

        // 4. Hizmetler (9 adet)
        if (!await context.Services.AnyAsync())
        {
            var services = new List<Service>
            {
                new()
                {
                    Name = "Genel Sağlık Muayenesi",
                    Description = "Kapsamlı fiziksel muayene, ateş ölçümü, kalp-akciğer oskültasyonu ve genel değerlendirme.",
                    DurationMinutes = 30,
                    Price = 650m,
                    IsActive = true,
                    ClinicId = clinic.Id
                },
                new()
                {
                    Name = "Yıllık Aşı ve Bağışıklık Takibi",
                    Description = "Yaşa ve türe uygun koruyucu aşılama, dijital aşı karnesi ve doz takibi.",
                    DurationMinutes = 20,
                    Price = 480m,
                    IsActive = true,
                    ClinicId = clinic.Id
                },
                new()
                {
                    Name = "Cerrahi & Kısırlaştırma Operasyonu",
                    Description = "Steril ameliyathane ortamında güvenli anestezi ve operasyon sonrası izlem.",
                    DurationMinutes = 90,
                    Price = 3800m,
                    IsActive = true,
                    ClinicId = clinic.Id
                },
                new()
                {
                    Name = "Ultrasonik Diş Temizliği",
                    Description = "Ultrasonik cihaz ile diş taşı temizliği, diş eti bakımı ve ağız sağlığı kontrolü.",
                    DurationMinutes = 45,
                    Price = 1650m,
                    IsActive = true,
                    ClinicId = clinic.Id
                },
                new()
                {
                    Name = "Dermatoloji & Cilt Bakımı",
                    Description = "Alerji, mantar, tüy dökülmesi ve cilt hassasiyetlerine yönelik teşhis ve bakım.",
                    DurationMinutes = 40,
                    Price = 900m,
                    IsActive = true,
                    ClinicId = clinic.Id
                },
                new()
                {
                    Name = "Egzotik Hayvan Muayenesi",
                    Description = "Kuş, tavşan, kanatlı ve egzotik türler için özel klinik muayene ve beslenme danışmanlığı.",
                    DurationMinutes = 30,
                    Price = 750m,
                    IsActive = true,
                    ClinicId = clinic.Id
                },
                new()
                {
                    Name = "Acil Müdahale",
                    Description = "Ani travma, zehirlenme ve solunum sıkıntısı gibi durumlarda öncelikli ilk müdahale.",
                    DurationMinutes = 10,
                    Price = 400m,
                    IsActive = true,
                    ClinicId = clinic.Id
                },
                new()
                {
                    Name = "Kimliklendirme ve Kayıt: Mikroçip Uygulaması",
                    Description = "Ulusal kayıt sistemine uyumlu steril mikroçip takılması ve pasaport düzenleme.",
                    DurationMinutes = 30,
                    Price = 1000m,
                    IsActive = true,
                    ClinicId = clinic.Id
                },
                new()
                {
                    Name = "Hemogram",
                    Description = "Tam kan sayımı ve klinik laboratuvar sonuçlarının hızlı hekim değerlendirmesi.",
                    DurationMinutes = 20,
                    Price = 1750m,
                    IsActive = true,
                    ClinicId = clinic.Id
                }
            };

            context.Services.AddRange(services);
            await context.SaveChangesAsync();
        }

        var allServices = await context.Services.ToListAsync();
        var sGenel = allServices.First(s => s.Name == "Genel Sağlık Muayenesi");
        var sAsi = allServices.First(s => s.Name == "Yıllık Aşı ve Bağışıklık Takibi");
        var sCerrahi = allServices.First(s => s.Name == "Cerrahi & Kısırlaştırma Operasyonu");
        var sDis = allServices.First(s => s.Name == "Ultrasonik Diş Temizliği");
        var sDerma = allServices.First(s => s.Name == "Dermatoloji & Cilt Bakımı");
        var sEgzotik = allServices.First(s => s.Name == "Egzotik Hayvan Muayenesi");
        var sAcil = allServices.First(s => s.Name == "Acil Müdahale");
        var sMikrocip = allServices.First(s => s.Name == "Kimliklendirme ve Kayıt: Mikroçip Uygulaması");
        var sHemogram = allServices.First(s => s.Name == "Hemogram");

        // 5. Veteriner Hekimler (3 adet)
        if (!await context.Veterinarians.AnyAsync())
        {
            var vets = new List<Veterinarian>
            {
                new()
                {
                    FullName = "Recep Gültaş",
                    Title = "Uzm. Vet. Hek.",
                    Specialty = "Küçük Hayvan & İç Hastalıkları",
                    Bio = "Küçük hayvan dahiliyesi, klinik laboratuvar değerlendirmesi ve koruyucu hekimlik alanında uzmanlaşmıştır.",
                    Phone = "0532 538 54 01",
                    IsActive = true,
                    ClinicId = clinic.Id,
                    UserId = vetRecepUser.Id
                },
                new()
                {
                    FullName = "Sena Ateş",
                    Title = "Vet. Hek.",
                    Specialty = "Yumuşak Doku Cerrahisi & Diş",
                    Bio = "Yumuşak doku cerrahisi, kısırlaştırma operasyonları, acil müdahale ve veteriner diş sağlığı üzerine çalışmaktadır.",
                    Phone = "0533 538 54 02",
                    IsActive = true,
                    ClinicId = clinic.Id,
                    UserId = vetSenaUser.Id
                },
                new()
                {
                    FullName = "Harun Arslan",
                    Title = "Vet. Hek.",
                    Specialty = "Egzotik Hayvan & Dermatoloji",
                    Bio = "Kuş, kanatlı ve egzotik hayvan muayenelerinin yanı sıra dermatolojik hastalıkların tanı ve tedavisini yürütmektedir.",
                    Phone = "0534 538 54 03",
                    IsActive = true,
                    ClinicId = clinic.Id,
                    UserId = vetHarunUser.Id
                }
            };

            context.Veterinarians.AddRange(vets);
            await context.SaveChangesAsync();
        }

        var allVets = await context.Veterinarians.ToListAsync();
        var vetRecep = allVets.First(v => v.UserId == vetRecepUser.Id);
        var vetSena = allVets.First(v => v.UserId == vetSenaUser.Id);
        var vetHarun = allVets.First(v => v.UserId == vetHarunUser.Id);

        // 6. Veteriner <-> Hizmet Eşleştirmeleri (9 hizmetin tamamını kapsar)
        if (!await context.VeterinarianServices.AnyAsync())
        {
            var vetServices = new List<VeterinarianService>
            {
                // Recep Gültaş
                new() { VeterinarianId = vetRecep.Id, ServiceId = sGenel.Id },
                new() { VeterinarianId = vetRecep.Id, ServiceId = sAsi.Id },
                new() { VeterinarianId = vetRecep.Id, ServiceId = sDerma.Id },
                new() { VeterinarianId = vetRecep.Id, ServiceId = sAcil.Id },
                new() { VeterinarianId = vetRecep.Id, ServiceId = sHemogram.Id },

                // Sena Ateş
                new() { VeterinarianId = vetSena.Id, ServiceId = sGenel.Id },
                new() { VeterinarianId = vetSena.Id, ServiceId = sCerrahi.Id },
                new() { VeterinarianId = vetSena.Id, ServiceId = sDis.Id },
                new() { VeterinarianId = vetSena.Id, ServiceId = sAsi.Id },
                new() { VeterinarianId = vetSena.Id, ServiceId = sAcil.Id },
                new() { VeterinarianId = vetSena.Id, ServiceId = sMikrocip.Id },

                // Harun Arslan
                new() { VeterinarianId = vetHarun.Id, ServiceId = sEgzotik.Id },
                new() { VeterinarianId = vetHarun.Id, ServiceId = sDerma.Id },
                new() { VeterinarianId = vetHarun.Id, ServiceId = sGenel.Id },
                new() { VeterinarianId = vetHarun.Id, ServiceId = sAsi.Id },
                new() { VeterinarianId = vetHarun.Id, ServiceId = sMikrocip.Id },
                new() { VeterinarianId = vetHarun.Id, ServiceId = sHemogram.Id }
            };

            context.VeterinarianServices.AddRange(vetServices);
            await context.SaveChangesAsync();
        }

        // 7. Veteriner Müsaitlik Saatleri (Pazartesi - Cuma farklılaştırılmış programlar)
        if (!await context.VeterinarianAvailabilities.AnyAsync())
        {
            var availabilities = new List<VeterinarianAvailability>();

            // Recep Gültaş: Pazartesi - Cuma, 09:30 - 17:30
            DayOfWeek[] recepDays = [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];
            foreach (var day in recepDays)
            {
                availabilities.Add(new VeterinarianAvailability
                {
                    VeterinarianId = vetRecep.Id,
                    DayOfWeek = day,
                    StartTime = new TimeSpan(9, 30, 0),
                    EndTime = new TimeSpan(17, 30, 0),
                    IsActive = true
                });
            }

            // Sena Ateş: Pazartesi, Salı, Perşembe, Cuma (Çarşamba izinli), 10:00 - 18:30
            DayOfWeek[] senaDays = [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Friday];
            foreach (var day in senaDays)
            {
                availabilities.Add(new VeterinarianAvailability
                {
                    VeterinarianId = vetSena.Id,
                    DayOfWeek = day,
                    StartTime = new TimeSpan(10, 0, 0),
                    EndTime = new TimeSpan(18, 30, 0),
                    IsActive = true
                });
            }

            // Harun Arslan: Pazartesi - Cuma, 10:30 - 19:00
            DayOfWeek[] harunDays = [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];
            foreach (var day in harunDays)
            {
                availabilities.Add(new VeterinarianAvailability
                {
                    VeterinarianId = vetHarun.Id,
                    DayOfWeek = day,
                    StartTime = new TimeSpan(10, 30, 0),
                    EndTime = new TimeSpan(19, 0, 0),
                    IsActive = true
                });
            }

            context.VeterinarianAvailabilities.AddRange(availabilities);
            await context.SaveChangesAsync();
        }

        // 8. Evcil Hayvanlar (4 adet)
        if (!await context.Pets.AnyAsync())
        {
            var pets = new List<Pet>
            {
                new()
                {
                    Name = "Bethoven",
                    Species = "Köpek",
                    Breed = "St. Bernard",
                    BirthDate = new DateTime(2022, 4, 12),
                    WeightKg = 34.5,
                    OwnerId = uyeKeremUser.Id
                },
                new()
                {
                    Name = "Kuki",
                    Species = "Kedi",
                    Breed = "Scottish Fold",
                    BirthDate = new DateTime(2023, 8, 22),
                    WeightKg = 3.9,
                    OwnerId = uyeKeremUser.Id
                },
                new()
                {
                    Name = "Cankuş",
                    Species = "Kuş",
                    Breed = "Muhabbet Kuşu",
                    BirthDate = new DateTime(2024, 6, 5),
                    WeightKg = 0.04,
                    OwnerId = uyeKeremUser.Id
                },
                new()
                {
                    Name = "Maviş",
                    Species = "Kuş",
                    Breed = "Sultan Papağanı",
                    BirthDate = new DateTime(2023, 11, 15),
                    WeightKg = 0.11,
                    OwnerId = uyeElifUser.Id
                }
            };

            context.Pets.AddRange(pets);
            await context.SaveChangesAsync();
        }

        var allPets = await context.Pets.ToListAsync();
        var petBethoven = allPets.First(p => p.Name == "Bethoven");
        var petKuki = allPets.First(p => p.Name == "Kuki");
        var petCankus = allPets.First(p => p.Name == "Cankuş");
        var petMavis = allPets.First(p => p.Name == "Maviş");

        // 9. Aşı Kayıtları (6 adet)
        if (!await context.VaccinationRecords.AnyAsync())
        {
            var today = DateTime.Today;
            var vaccinations = new List<VaccinationRecord>
            {
                new()
                {
                    PetId = petBethoven.Id,
                    VaccineName = "Karma Aşı",
                    DateAdministered = today.AddMonths(-6),
                    NextDueDate = today.AddMonths(6),
                    Notes = "Yan etki gözlenmedi, genel kondisyon mükemmel.",
                    VeterinarianId = vetRecep.Id
                },
                new()
                {
                    PetId = petBethoven.Id,
                    VaccineName = "Kuduz Aşısı",
                    DateAdministered = today.AddYears(-1).AddDays(11),
                    NextDueDate = today.AddDays(11),
                    Notes = "Yaklaşan yıllık kuduz aşısı dozu.",
                    VeterinarianId = vetRecep.Id
                },
                new()
                {
                    PetId = petKuki.Id,
                    VaccineName = "İç/Dış Parazit Uygulaması",
                    DateAdministered = today.AddMonths(-3),
                    NextDueDate = today.AddMonths(1),
                    Notes = "İç ve dış parazit koruması sorunsuz tamamlandı.",
                    VeterinarianId = vetSena.Id
                },
                new()
                {
                    PetId = petKuki.Id,
                    VaccineName = "Lösemi Aşısı",
                    DateAdministered = today.AddYears(-1).AddDays(18),
                    NextDueDate = today.AddDays(18),
                    Notes = "Yaklaşan yıllık FeLV (Lösemi) aşısı tekrarı.",
                    VeterinarianId = vetSena.Id
                },
                new()
                {
                    PetId = petCankus.Id,
                    VaccineName = "Vitamin & Bağışıklık Takviyesi",
                    DateAdministered = today.AddMonths(-2),
                    NextDueDate = today.AddMonths(4),
                    Notes = "Mevsimsel tüy değişimi döneminde destekleyici kür.",
                    VeterinarianId = vetHarun.Id
                },
                new()
                {
                    PetId = petMavis.Id,
                    VaccineName = "Parazit & Solunum Koruyucu Uygulaması",
                    DateAdministered = today.AddMonths(-1),
                    NextDueDate = today.AddMonths(5),
                    Notes = "Koruyucu damla ve solunum yolu kontrolü yapıldı.",
                    VeterinarianId = vetHarun.Id
                }
            };

            context.VaccinationRecords.AddRange(vaccinations);
            await context.SaveChangesAsync();
        }

        // 10. Örnek Randevular (4 adet — hekimlerin gerçek çalışma saatleriyle tam uyumlu)
        if (!await context.Appointments.AnyAsync())
        {
            var today = DateTime.Today;

            // Geçmiş hafta içi iş günü (Cumartesi/Pazar ise Cuma'ya çek)
            var pastWeekday = today.AddDays(-7);
            if (pastWeekday.DayOfWeek == DayOfWeek.Saturday)
            {
                pastWeekday = pastWeekday.AddDays(-1);
            }
            else if (pastWeekday.DayOfWeek == DayOfWeek.Sunday)
            {
                pastWeekday = pastWeekday.AddDays(-2);
            }

            // Gelecek haftanın Pazartesi, Salı ve Perşembe günleri
            int daysUntilNextMonday = ((int)DayOfWeek.Monday - (int)today.DayOfWeek + 7) % 7;
            if (daysUntilNextMonday == 0)
            {
                daysUntilNextMonday = 7;
            }
            var nextMonday = today.AddDays(daysUntilNextMonday);
            var nextTuesday = nextMonday.AddDays(1);
            var nextThursday = nextMonday.AddDays(3);

            var appointments = new List<Appointment>
            {
                new()
                {
                    PetId = petBethoven.Id,
                    VeterinarianId = vetRecep.Id,
                    ServiceId = sGenel.Id,
                    OwnerId = uyeKeremUser.Id,
                    AppointmentDate = pastWeekday.AddHours(10).AddMinutes(30),
                    DurationMinutes = sGenel.DurationMinutes,
                    Price = sGenel.Price,
                    Status = AppointmentStatus.Tamamlandi,
                    OwnerNotes = "Yıllık rutin kontrol ve hafif tüy dökülmesi.",
                    ExaminationNotes = "Genel durum iyi, vücut ısısı 38.4°C, kalp ve akciğer oskültasyonu normal, kulak ve diş kontrolü temiz. Mevsimsel tüy dökülmesi için omega-3 desteği ve 6 ay sonra iç/dış parazit tekrarı önerildi.",
                    CreatedAt = pastWeekday.AddDays(-2)
                },
                new()
                {
                    PetId = petKuki.Id,
                    VeterinarianId = vetSena.Id,
                    ServiceId = sAsi.Id,
                    OwnerId = uyeKeremUser.Id,
                    AppointmentDate = nextMonday.AddHours(11),
                    DurationMinutes = sAsi.DurationMinutes,
                    Price = sAsi.Price,
                    Status = AppointmentStatus.Onaylandi,
                    OwnerNotes = "Yıllık aşı ve bağışıklık takibi randevusu.",
                    CreatedAt = DateTime.Now.AddDays(-1)
                },
                new()
                {
                    PetId = petCankus.Id,
                    VeterinarianId = vetHarun.Id,
                    ServiceId = sEgzotik.Id,
                    OwnerId = uyeKeremUser.Id,
                    AppointmentDate = nextTuesday.AddHours(14),
                    DurationMinutes = sEgzotik.DurationMinutes,
                    Price = sEgzotik.Price,
                    Status = AppointmentStatus.Bekliyor,
                    OwnerNotes = "Gaga, tüy ve genel egzotik kontrolü.",
                    CreatedAt = DateTime.Now
                },
                new()
                {
                    PetId = petMavis.Id,
                    VeterinarianId = vetHarun.Id,
                    ServiceId = sEgzotik.Id,
                    OwnerId = uyeElifUser.Id,
                    AppointmentDate = nextThursday.AddHours(15),
                    DurationMinutes = sEgzotik.DurationMinutes,
                    Price = sEgzotik.Price,
                    Status = AppointmentStatus.Bekliyor,
                    OwnerNotes = "Kanat ve solunum kontrolü için randevu talep ediyoruz.",
                    CreatedAt = DateTime.Now
                }
            };

            context.Appointments.AddRange(appointments);
            await context.SaveChangesAsync();
        }
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        McpTokenService mcpTokenService,
        string email,
        string password,
        string fullName,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Kullanıcı oluşturulamadı ({email}): {errors}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }

        await mcpTokenService.GetOrCreateTokenAsync(user);

        return user;
    }
}
