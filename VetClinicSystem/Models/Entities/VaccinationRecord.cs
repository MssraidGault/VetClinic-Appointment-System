using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models.Entities;

public class VaccinationRecord
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(120, ErrorMessage = "Aşı adı en fazla 120 karakter olabilir.")]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uygulama tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Uygulama Tarihi")]
    public DateTime DateAdministered { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz Tarihi")]
    public DateTime? NextDueDate { get; set; }

    [StringLength(500, ErrorMessage = "Notlar en fazla 500 karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }

    [Display(Name = "Uygulayan Veteriner")]
    public int? VeterinarianId { get; set; }

    public Pet? Pet { get; set; }
    public Veterinarian? Veterinarian { get; set; }
}
