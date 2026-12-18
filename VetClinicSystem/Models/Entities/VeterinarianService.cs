using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models.Entities;

public class VeterinarianService
{
    [Display(Name = "Veteriner Hekim")]
    public int VeterinarianId { get; set; }

    [Display(Name = "Hizmet")]
    public int ServiceId { get; set; }

    public Veterinarian? Veterinarian { get; set; }
    public Service? Service { get; set; }
}
