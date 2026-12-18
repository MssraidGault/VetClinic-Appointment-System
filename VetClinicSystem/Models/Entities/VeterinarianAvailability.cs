using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models.Entities;

public class VeterinarianAvailability
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Gün seçimi zorunludur.")]
    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; }

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç Saati")]
    public TimeSpan StartTime { get; set; }

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [Display(Name = "Bitiş Saati")]
    public TimeSpan EndTime { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    public Veterinarian? Veterinarian { get; set; }
}
