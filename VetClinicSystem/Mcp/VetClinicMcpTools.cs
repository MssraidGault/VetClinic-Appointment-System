using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetClinicSystem.Data;
using VetClinicSystem.Models.ViewModels;
using VetClinicSystem.Services;

namespace VetClinicSystem.Mcp;

[McpServerToolType]
public class VetClinicMcpTools
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly AppointmentService _appointmentService;
    private readonly VaccinationService _vaccinationService;
    private readonly ApplicationDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public VetClinicMcpTools(
        AppointmentService appointmentService,
        VaccinationService vaccinationService,
        ApplicationDbContext context,
        IHttpContextAccessor httpContextAccessor)
    {
        _appointmentService = appointmentService;
        _vaccinationService = vaccinationService;
        _context = context;
        _httpContextAccessor = httpContextAccessor;
    }

    [McpServerTool(Name = "hizmetleri_listele")]
    [Description("Klinikte sunulan aktif hizmetleri (ID, ad, süre, ücret) ve aktif veteriner hekimleri (ID, ad, uzmanlık, verebildikleri hizmet ID'leri) listeler.")]
    public async Task<string> HizmetleriListeleAsync()
    {
        var (userId, _) = GetCurrentUser();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return SerializeError("Yetkisiz erişim. Geçerli bir MCP token ile bağlanmanız gerekir.");
        }

        var hizmetler = await _context.Services
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.Id)
            .Select(s => new
            {
                id = s.Id,
                ad = s.Name,
                aciklama = s.Description,
                sureDakika = s.DurationMinutes,
                ucretTL = s.Price
            })
            .ToListAsync();

        var veterinerler = await _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.VeterinarianServices)
            .Where(v => v.IsActive)
            .OrderBy(v => v.Id)
            .Select(v => new
            {
                id = v.Id,
                adSoyad = (v.Title + " " + v.FullName).Trim(),
                uzmanlik = v.Specialty,
                hizmetIdleri = v.VeterinarianServices.Select(vs => vs.ServiceId).OrderBy(id => id).ToList()
            })
            .ToListAsync();

        return JsonSerializer.Serialize(new
        {
            basarili = true,
            hizmetler,
            veterinerler
        }, JsonOptions);
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Seçilen hizmet ID ve tarih (yyyy-MM-dd) için çakışmasız müsait veteriner hekimleri ve uygun randevu saatlerini listeler.")]
    public async Task<string> UygunSaatlerAsync(
        [Description("Hizmet ID (hizmetleri_listele aracından öğrenilebilir).")] int hizmetId,
        [Description("Randevu tarihi (yyyy-MM-dd formatında, örn: 2026-12-21).")] string tarih)
    {
        var (userId, _) = GetCurrentUser();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return SerializeError("Yetkisiz erişim. Geçerli bir MCP token ile bağlanmanız gerekir.");
        }

        if (!DateTime.TryParseExact(tarih?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
        {
            return SerializeError("Tarih formatı geçersiz. Lütfen yyyy-MM-dd formatında giriniz (örn: 2026-12-21).");
        }

        var result = await _appointmentService.GetAvailableSlotsAsync(hizmetId, parsedDate);
        if (!result.Success)
        {
            return SerializeError(result.ErrorMessage ?? "Uygun saatler sorgulanamadı.");
        }

        return JsonSerializer.Serialize(new
        {
            basarili = true,
            hizmetId,
            tarih = parsedDate.ToString("yyyy-MM-dd"),
            toplamUygunSaat = result.Data?.Count ?? 0,
            uygunSaatler = result.Data
        }, JsonOptions);
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Evcil hayvanın adına göre geçmiş aşı kayıtlarını ve yaklaşan aşı dozlarını getirir. Üyeler sadece kendi evcil hayvanlarını görüntüleyebilir.")]
    public async Task<string> AsiTakvimiAsync(
        [Description("Evcil hayvanın adı (örn: Pamuk, Karabaş).")] string hayvanAdi)
    {
        var (userId, isAdminOrVet) = GetCurrentUser();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return SerializeError("Yetkisiz erişim. Geçerli bir MCP token ile bağlanmanız gerekir.");
        }

        if (string.IsNullOrWhiteSpace(hayvanAdi))
        {
            return SerializeError("Evcil hayvan adı boş olamaz.");
        }

        var result = await _vaccinationService.GetPetVaccinationScheduleAsync(
            ownerId: userId,
            isAdminOrVet: isAdminOrVet,
            petName: hayvanAdi.Trim());

        if (!result.Success || result.Data is null)
        {
            return SerializeError(result.ErrorMessage ?? "Evcil hayvan bulunamadı veya bu kayda erişim yetkiniz yok.");
        }

        return JsonSerializer.Serialize(new
        {
            basarili = true,
            asiTakvimi = result.Data
        }, JsonOptions);
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Giriş yapmış kullanıcının kendi evcil hayvanı için müsaitlik ve çakışma kurallarını kontrol ederek yeni bir 'Bekliyor' randevusu oluşturur.")]
    public async Task<string> RandevuOlusturAsync(
        [Description("Kullanıcıya ait evcil hayvanın adı (örn: Pamuk).")] string hayvanAdi,
        [Description("Hizmet ID (hizmetleri_listele aracından alınır).")] int hizmetId,
        [Description("Veteriner hekim ID (hizmetleri_listele veya uygun_saatler aracından alınır).")] int veterinerId,
        [Description("Randevu tarih ve saati (yyyy-MM-dd HH:mm veya ISO 8601 formatında, örn: 2026-12-21 10:00).")] string tarihSaat,
        [Description("Varsa şikayet veya ek not (opsiyonel).")] string? notlar = null)
    {
        var (userId, _) = GetCurrentUser();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return SerializeError("Yetkisiz erişim. Geçerli bir MCP token ile bağlanmanız gerekir.");
        }

        if (string.IsNullOrWhiteSpace(hayvanAdi))
        {
            return SerializeError("Evcil hayvan adı belirtilmelidir.");
        }

        // IDOR koruması: yalnızca kullanıcının kendi evcil hayvanları içinde ara
        var normalizedPetName = hayvanAdi.Trim().ToLower();
        var pet = await _context.Pets
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.OwnerId == userId && p.Name.ToLower() == normalizedPetName);

        if (pet is null)
        {
            return SerializeError($"Hesabınıza kayıtlı \"{hayvanAdi.Trim()}\" adlı bir evcil hayvan bulunamadı.");
        }

        string[] formats = ["yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss"];
        bool parsed = DateTime.TryParseExact(
                          tarihSaat?.Trim(),
                          formats,
                          CultureInfo.InvariantCulture,
                          DateTimeStyles.None,
                          out var parsedDateTime)
                      || DateTime.TryParse(tarihSaat?.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedDateTime);

        if (!parsed)
        {
            return SerializeError("Tarih ve saat formatı geçersiz. Lütfen 'yyyy-MM-dd HH:mm' formatında giriniz (örn: 2026-12-21 10:00).");
        }

        var result = await _appointmentService.CreateAppointmentAsync(
            ownerId: userId,
            petId: pet.Id,
            serviceId: hizmetId,
            veterinarianId: veterinerId,
            appointmentDate: parsedDateTime,
            ownerNotes: notlar);

        if (!result.Success || result.Data is null)
        {
            return SerializeError(result.ErrorMessage ?? "Randevu oluşturulamadı.");
        }

        var created = await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
            .FirstAsync(a => a.Id == result.Data.Id);

        return JsonSerializer.Serialize(new
        {
            basarili = true,
            mesaj = "Randevu başarıyla oluşturuldu.",
            randevu = new
            {
                id = created.Id,
                hayvanAdi = pet.Name,
                hizmetAdi = created.Service?.Name,
                veterinerAdi = created.Veterinarian is null
                    ? null
                    : $"{created.Veterinarian.Title} {created.Veterinarian.FullName}".Trim(),
                tarihSaat = created.AppointmentDate.ToString("yyyy-MM-dd HH:mm"),
                sureDakika = created.DurationMinutes,
                ucretTL = created.Price,
                durum = TurkishDateHelper.GetStatusText(created.Status),
                notlar = created.OwnerNotes
            }
        }, JsonOptions);
    }

    private (string? UserId, bool IsAdminOrVet) GetCurrentUser()
    {
        var principal = _httpContextAccessor.HttpContext?.User;
        if (principal?.Identity?.IsAuthenticated != true)
        {
            return (null, false);
        }

        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdminOrVet = principal.IsInRole("Admin") || principal.IsInRole("Veteriner");
        return (userId, isAdminOrVet);
    }

    private static string SerializeError(string message)
    {
        return JsonSerializer.Serialize(new
        {
            basarili = false,
            hata = message
        }, JsonOptions);
    }
}
