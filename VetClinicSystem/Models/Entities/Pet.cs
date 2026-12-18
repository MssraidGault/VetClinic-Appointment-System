using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models.Entities;

public class Pet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(80, ErrorMessage = "Evcil hayvan adı en fazla 80 karakter olabilir.")]
    [Display(Name = "Evcil Hayvan Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür alanı zorunludur.")]
    [StringLength(50, ErrorMessage = "Tür en fazla 50 karakter olabilir.")]
    [Display(Name = "Tür")]
    public string Species { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk alanı zorunludur.")]
    [StringLength(80, ErrorMessage = "Irk en fazla 80 karakter olabilir.")]
    [Display(Name = "Irk")]
    public string Breed { get; set; } = string.Empty;

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateTime BirthDate { get; set; }

    [Required(ErrorMessage = "Ağırlık alanı zorunludur.")]
    [Range(0.01, 200, ErrorMessage = "Ağırlık 0.01 ile 200 kg arasında olmalıdır.")]
    [Display(Name = "Ağırlık (kg)")]
    public double WeightKg { get; set; }

    [StringLength(300, ErrorMessage = "Fotoğraf yolu en fazla 300 karakter olabilir.")]
    [Display(Name = "Fotoğraf Yolu")]
    public string? PhotoPath { get; set; }

    [Required(ErrorMessage = "Hayvan sahibi zorunludur.")]
    [Display(Name = "Hayvan Sahibi")]
    public string OwnerId { get; set; } = string.Empty;

    public ApplicationUser? Owner { get; set; }
    public ICollection<VaccinationRecord> VaccinationRecords { get; set; } = new List<VaccinationRecord>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
