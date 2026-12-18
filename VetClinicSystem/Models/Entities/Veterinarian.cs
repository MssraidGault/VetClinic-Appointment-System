using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models.Entities;

public class Veterinarian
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

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }

    [Display(Name = "Kullanıcı Hesabı")]
    public string? UserId { get; set; }

    public Clinic? Clinic { get; set; }
    public ApplicationUser? User { get; set; }
    public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();
    public ICollection<VeterinarianAvailability> Availabilities { get; set; } = new List<VeterinarianAvailability>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
