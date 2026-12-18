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

        // 2. Kullanıcılar
        var adminUser = await EnsureUserAsync(
            userManager, mcpTokenService, "b241210010@sakarya.edu.tr", "sau", "Mirsad Gültaş", "Admin");

        var vetAyseUser = await EnsureUserAsync(
            userManager, mcpTokenService, "dr.ayse@vetklinik.com", "vet123", "Dr. Ayşe Yılmaz", "Veteriner");

        var vetMehmetUser = await EnsureUserAsync(
            userManager, mcpTokenService, "dr.mehmet@vetklinik.com", "vet123", "Dr. Mehmet Kaya", "Veteriner");

        var uye1User = await EnsureUserAsync(
            userManager, mcpTokenService, "uye@vetklinik.com", "uye123", "Ahmet Demir", "Uye");

        var uye2User = await EnsureUserAsync(
            userManager, mcpTokenService, "zeynep@vetklinik.com", "uye123", "Zeynep Arslan", "Uye");

        // 3. Klinik (Tek klinik)
        var clinic = await context.Clinics.OrderBy(c => c.Id).FirstOrDefaultAsync();
        if (clinic is null)
        {
            clinic = new Clinic
            {
                Name = "PatiDost Veteriner Kliniği",
                Address = "Cumhuriyet Mah. Çark Cad. No:42, Adapazarı / Sakarya",
                Phone = "0264 275 40 50",
                Email = "info@patidostvet.com",
                OpeningTime = new TimeSpan(9, 0, 0),
                ClosingTime = new TimeSpan(18, 0, 0),
                WorkingDays = "Pazartesi - Cumartesi",
                Description = "Adapazarı merkezde evcil dostlarınız için muayene, aşılama, cerrahi ve bakım hizmetleri sunan modern veteriner kliniği."
            };
            context.Clinics.Add(clinic);
            await context.SaveChangesAsync();
        }

        // 4. Hizmetler (5 adet)
        if (!await context.Services.AnyAsync())
        {
            var services = new List<Service>
            {
                new()
                {
                    Name = "Genel Muayene",
                    Description = "Kapsamlı fiziksel muayene, ateş ve kalp-akciğer kontrolü.",
                    DurationMinutes = 30,
                    Price = 600m,
                    IsActive = true,
                    ClinicId = clinic.Id
                },
                new()
                {
                    Name = "Karma ve Kuduz Aşısı",
                    Description = "Yıllık koruyucu karma ve kuduz aşılama uygulaması.",
                    DurationMinutes = 20,
                    Price = 450m,
                    IsActive = true,
                    ClinicId = clinic.Id
                },
                new()
                {
                    Name = "Kısırlaştırma Operasyonu",
                    Description = "Anestezi altında steril ameliyathane ortamında kısırlaştırma işlemi.",
                    DurationMinutes = 90,
                    Price = 3500m,
                    IsActive = true,
                    ClinicId = clinic.Id
                },
                new()
                {
                    Name = "Diş Taşı Temizliği",
                    Description = "Ultrasonik cihaz ile diş taşı temizliği ve ağız sağlığı kontrolü.",
                    DurationMinutes = 45,
                    Price = 1500m,
                    IsActive = true,
                    ClinicId = clinic.Id
                },
                new()
                {
                    Name = "Tıraş ve Bakım",
                    Description = "Hijyenik tüy kesimi, banyo, kulak ve tırnak bakımı.",
                    DurationMinutes = 60,
                    Price = 800m,
                    IsActive = true,
                    ClinicId = clinic.Id
                }
            };

            context.Services.AddRange(services);
            await context.SaveChangesAsync();
        }

        var allServices = await context.Services.ToListAsync();
        var sMuayene = allServices.First(s => s.Name == "Genel Muayene");
        var sAsi = allServices.First(s => s.Name == "Karma ve Kuduz Aşısı");
        var sKisirlastirma = allServices.First(s => s.Name == "Kısırlaştırma Operasyonu");
        var sDis = allServices.First(s => s.Name == "Diş Taşı Temizliği");
        var sTiras = allServices.First(s => s.Name == "Tıraş ve Bakım");

        // 5. Veteriner Hekimler (2 adet)
        if (!await context.Veterinarians.AnyAsync())
        {
            var vets = new List<Veterinarian>
            {
                new()
                {
                    FullName = "Dr. Ayşe Yılmaz",
                    Title = "Vet. Hek.",
                    Specialty = "Küçük Hayvan & Dahiliye",
                    Bio = "10 yılı aşkın süredir kedi ve köpek dahiliyesi, koruyucu hekimlik ve aşılama alanında hizmet vermektedir.",
                    Phone = "0532 100 20 30",
                    IsActive = true,
                    ClinicId = clinic.Id,
                    UserId = vetAyseUser.Id
                },
                new()
                {
                    FullName = "Dr. Mehmet Kaya",
                    Title = "Vet. Hek.",
                    Specialty = "Cerrahi & Diş Sağlığı",
                    Bio = "Yumuşak doku cerrahisi, kısırlaştırma operasyonları ve veteriner diş hekimliği konusunda uzmanlaşmıştır.",
                    Phone = "0533 200 30 40",
                    IsActive = true,
                    ClinicId = clinic.Id,
                    UserId = vetMehmetUser.Id
                }
            };

            context.Veterinarians.AddRange(vets);
            await context.SaveChangesAsync();
        }

        var allVets = await context.Veterinarians.ToListAsync();
        var vetAyse = allVets.First(v => v.UserId == vetAyseUser.Id);
        var vetMehmet = allVets.First(v => v.UserId == vetMehmetUser.Id);

        // 6. Veteriner <-> Hizmet Eşleştirmeleri
        if (!await context.VeterinarianServices.AnyAsync())
        {
            var vetServices = new List<VeterinarianService>
            {
                // Dr. Ayşe Yılmaz: Genel Muayene, Aşı, Tıraş ve Bakım
                new() { VeterinarianId = vetAyse.Id, ServiceId = sMuayene.Id },
                new() { VeterinarianId = vetAyse.Id, ServiceId = sAsi.Id },
                new() { VeterinarianId = vetAyse.Id, ServiceId = sTiras.Id },

                // Dr. Mehmet Kaya: Genel Muayene, Kısırlaştırma, Diş Taşı Temizliği, Aşı
                new() { VeterinarianId = vetMehmet.Id, ServiceId = sMuayene.Id },
                new() { VeterinarianId = vetMehmet.Id, ServiceId = sKisirlastirma.Id },
                new() { VeterinarianId = vetMehmet.Id, ServiceId = sDis.Id },
                new() { VeterinarianId = vetMehmet.Id, ServiceId = sAsi.Id }
            };

            context.VeterinarianServices.AddRange(vetServices);
            await context.SaveChangesAsync();
        }

        // 7. Veteriner Müsaitlik Saatleri (Pazartesi - Cumartesi, 09:00 - 17:00)
        if (!await context.VeterinarianAvailabilities.AnyAsync())
        {
            DayOfWeek[] workDays =
            [
                DayOfWeek.Monday,
                DayOfWeek.Tuesday,
                DayOfWeek.Wednesday,
                DayOfWeek.Thursday,
                DayOfWeek.Friday,
                DayOfWeek.Saturday
            ];

            var availabilities = new List<VeterinarianAvailability>();
            foreach (var vet in allVets)
            {
                foreach (var day in workDays)
                {
                    availabilities.Add(new VeterinarianAvailability
                    {
                        VeterinarianId = vet.Id,
                        DayOfWeek = day,
                        StartTime = new TimeSpan(9, 0, 0),
                        EndTime = new TimeSpan(17, 0, 0),
                        IsActive = true
                    });
                }
            }

            context.VeterinarianAvailabilities.AddRange(availabilities);
            await context.SaveChangesAsync();
        }

        // 8. Evcil Hayvanlar (3 adet)
        if (!await context.Pets.AnyAsync())
        {
            var pets = new List<Pet>
            {
                new()
                {
                    Name = "Pamuk",
                    Species = "Kedi",
                    Breed = "British Shorthair",
                    BirthDate = new DateTime(2023, 5, 14),
                    WeightKg = 4.2,
                    OwnerId = uye1User.Id
                },
                new()
                {
                    Name = "Karabaş",
                    Species = "Köpek",
                    Breed = "Golden Retriever",
                    BirthDate = new DateTime(2022, 9, 20),
                    WeightKg = 28.5,
                    OwnerId = uye1User.Id
                },
                new()
                {
                    Name = "Boncuk",
                    Species = "Kedi",
                    Breed = "Tekir",
                    BirthDate = new DateTime(2024, 3, 10),
                    WeightKg = 3.6,
                    OwnerId = uye2User.Id
                }
            };

            context.Pets.AddRange(pets);
            await context.SaveChangesAsync();
        }

        var allPets = await context.Pets.ToListAsync();
        var petPamuk = allPets.First(p => p.Name == "Pamuk");
        var petKarabas = allPets.First(p => p.Name == "Karabaş");
        var petBoncuk = allPets.First(p => p.Name == "Boncuk");

        // 9. Aşı Kayıtları
        if (!await context.VaccinationRecords.AnyAsync())
        {
            var today = DateTime.Today;
            var vaccinations = new List<VaccinationRecord>
            {
                new()
                {
                    PetId = petPamuk.Id,
                    VaccineName = "Kuduz Aşısı",
                    DateAdministered = today.AddMonths(-6),
                    NextDueDate = today.AddMonths(6),
                    Notes = "Yıllık kuduz aşısı sorunsuz uygulandı.",
                    VeterinarianId = vetAyse.Id
                },
                new()
                {
                    PetId = petPamuk.Id,
                    VaccineName = "Karma Aşı",
                    DateAdministered = today.AddYears(-1).AddDays(12),
                    NextDueDate = today.AddDays(12),
                    Notes = "Yaklaşan yıllık karma aşı tekrarı.",
                    VeterinarianId = vetAyse.Id
                },
                new()
                {
                    PetId = petKarabas.Id,
                    VaccineName = "İç/Dış Parazit",
                    DateAdministered = today.AddMonths(-2),
                    NextDueDate = today.AddMonths(1),
                    Notes = "Tablet ve ense damlası uygulandı.",
                    VeterinarianId = vetMehmet.Id
                },
                new()
                {
                    PetId = petKarabas.Id,
                    VaccineName = "Kuduz Aşısı",
                    DateAdministered = today.AddYears(-1).AddDays(20),
                    NextDueDate = today.AddDays(20),
                    Notes = "Yaklaşan yıllık kuduz aşısı dozu.",
                    VeterinarianId = vetMehmet.Id
                },
                new()
                {
                    PetId = petBoncuk.Id,
                    VaccineName = "Karma Aşı",
                    DateAdministered = today.AddMonths(-4),
                    NextDueDate = today.AddMonths(8),
                    Notes = "İlk karma aşı tamamlandı.",
                    VeterinarianId = vetAyse.Id
                }
            };

            context.VaccinationRecords.AddRange(vaccinations);
            await context.SaveChangesAsync();
        }

        // 10. Örnek Randevular (3 adet)
        if (!await context.Appointments.AnyAsync())
        {
            var today = DateTime.Today;

            // Geçmiş iş günü (Pazar gününe denk gelirse Cumartesiye çek)
            var pastDate = today.AddDays(-7);
            if (pastDate.DayOfWeek == DayOfWeek.Sunday)
            {
                pastDate = pastDate.AddDays(-1);
            }

            // Gelecek haftanın Pazartesi ve Çarşamba günleri (hafta içi garantili)
            int daysUntilNextMonday = ((int)DayOfWeek.Monday - (int)today.DayOfWeek + 7) % 7;
            if (daysUntilNextMonday == 0)
            {
                daysUntilNextMonday = 7;
            }
            var nextMonday = today.AddDays(daysUntilNextMonday);
            var nextWednesday = nextMonday.AddDays(2);

            var appointments = new List<Appointment>
            {
                new()
                {
                    PetId = petPamuk.Id,
                    VeterinarianId = vetAyse.Id,
                    ServiceId = sMuayene.Id,
                    OwnerId = uye1User.Id,
                    AppointmentDate = pastDate.AddHours(10),
                    DurationMinutes = sMuayene.DurationMinutes,
                    Price = sMuayene.Price,
                    Status = AppointmentStatus.Tamamlandi,
                    OwnerNotes = "Yıllık rutin kontrol ve hafif tüy dökülmesi şikayeti.",
                    ExaminationNotes = "Genel sağlık durumu gayet iyi, ateş 38.4°C normal aralıkta. Mevsimsel tüy dökülmesi için haftada 2 kez tarama ve vitamin desteği önerildi.",
                    CreatedAt = pastDate.AddDays(-3)
                },
                new()
                {
                    PetId = petKarabas.Id,
                    VeterinarianId = vetMehmet.Id,
                    ServiceId = sAsi.Id,
                    OwnerId = uye1User.Id,
                    AppointmentDate = nextMonday.AddHours(11),
                    DurationMinutes = sAsi.DurationMinutes,
                    Price = sAsi.Price,
                    Status = AppointmentStatus.Onaylandi,
                    OwnerNotes = "Yıllık aşı yenilemesi için randevu alındı.",
                    CreatedAt = DateTime.Now.AddDays(-1)
                },
                new()
                {
                    PetId = petPamuk.Id,
                    VeterinarianId = vetAyse.Id,
                    ServiceId = sTiras.Id,
                    OwnerId = uye1User.Id,
                    AppointmentDate = nextWednesday.AddHours(14),
                    DurationMinutes = sTiras.DurationMinutes,
                    Price = sTiras.Price,
                    Status = AppointmentStatus.Bekliyor,
                    OwnerNotes = "Tırnak kesimi ve genel tüy bakımı talep ediyoruz.",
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
