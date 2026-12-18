using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinicSystem.Models.DTOs;
using VetClinicSystem.Models.Entities;

namespace VetClinicSystem.Models.ViewModels;

public class PetFormViewModel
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
    public DateTime BirthDate { get; set; } = DateTime.Today.AddYears(-1);

    [Required(ErrorMessage = "Ağırlık alanı zorunludur.")]
    [Range(0.01, 200, ErrorMessage = "Ağırlık 0.01 ile 200 kg arasında olmalıdır.")]
    [Display(Name = "Ağırlık (kg)")]
    public double WeightKg { get; set; }

    [Display(Name = "Fotoğraf (JPG, PNG, WEBP - Maks. 5 MB)")]
    public IFormFile? Photo { get; set; }

    public string? ExistingPhotoPath { get; set; }

    [Display(Name = "Hayvan Sahibi")]
    public string? OwnerId { get; set; }

    public List<SelectListItem> OwnerOptions { get; set; } = new();
}

public class PetDetailsViewModel
{
    public Pet Pet { get; set; } = null!;
    public VaccinationScheduleDto? VaccinationSchedule { get; set; }
    public List<Appointment> RecentAppointments { get; set; } = new();
}
