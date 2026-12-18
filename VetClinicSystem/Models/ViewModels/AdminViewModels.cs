using System.ComponentModel.DataAnnotations;
using VetClinicSystem.Models.Entities;

namespace VetClinicSystem.Models.ViewModels;

public class AdminDashboardViewModel
{
    public int TotalServices { get; set; }
    public int TotalVeterinarians { get; set; }
    public int TotalMembers { get; set; }
    public int TotalPets { get; set; }
    public int PendingAppointments { get; set; }
    public int TotalAppointments { get; set; }
    public List<Appointment> RecentAppointments { get; set; } = new();
}

public class VeterinarianFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Veteriner hekim adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad Soyad en fazla 100 karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ünvan alanı zorunludur.")]
    [StringLength(50, ErrorMessage = "Ünvan en fazla 50 karakter olabilir.")]
    [Display(Name = "Ünvan")]
    public string Title { get; set; } = "Vet. Hek.";

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(150, ErrorMessage = "Uzmanlık alanı en fazla 150 karakter olabilir.")]
    [Display(Name = "Uzmanlık Alanı")]
    public string Specialty { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Biyografi en fazla 1000 karakter olabilir.")]
    [Display(Name = "Biyografi")]
    public string? Bio { get; set; }

    [StringLength(25, ErrorMessage = "Telefon numarası en fazla 25 karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string? Phone { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    public string? UserId { get; set; }
    public string? LinkedUserEmail { get; set; }

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SelectedServiceIds { get; set; } = new();

    public List<Service> AvailableServices { get; set; } = new();

    // Opsiyonel kullanıcı hesabı oluşturma (Create ekranı için)
    [Display(Name = "Bu veteriner için giriş hesabı oluştur")]
    public bool CreateUserAccount { get; set; }

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "Hesap E-posta")]
    public string? AccountEmail { get; set; }

    [DataType(DataType.Password)]
    [Display(Name = "Hesap Şifresi")]
    public string? AccountPassword { get; set; }
}

public class AvailabilityInputViewModel
{
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Gün seçimi zorunludur.")]
    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; }

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç Saati")]
    public TimeSpan StartTime { get; set; } = new TimeSpan(9, 0, 0);

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [Display(Name = "Bitiş Saati")]
    public TimeSpan EndTime { get; set; } = new TimeSpan(17, 0, 0);

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;
}

public static class TurkishDateHelper
{
    public static string GetDayName(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        DayOfWeek.Sunday => "Pazar",
        _ => day.ToString()
    };

    public static string GetStatusText(AppointmentStatus status) => status switch
    {
        AppointmentStatus.Bekliyor => "Bekliyor",
        AppointmentStatus.Onaylandi => "Onaylandı",
        AppointmentStatus.Reddedildi => "Reddedildi",
        AppointmentStatus.Tamamlandi => "Tamamlandı",
        AppointmentStatus.IptalEdildi => "İptal Edildi",
        _ => status.ToString()
    };

    public static string GetStatusBadgeClass(AppointmentStatus status) => status switch
    {
        AppointmentStatus.Bekliyor => "bg-warning text-dark",
        AppointmentStatus.Onaylandi => "bg-primary",
        AppointmentStatus.Reddedildi => "bg-danger",
        AppointmentStatus.Tamamlandi => "bg-success",
        AppointmentStatus.IptalEdildi => "bg-secondary",
        _ => "bg-secondary"
    };
}
