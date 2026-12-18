using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinicSystem.Models.Entities;

namespace VetClinicSystem.Models.ViewModels;

public class VaccinationIndexViewModel
{
    public int? SelectedPetId { get; set; }
    public List<SelectListItem> PetFilterOptions { get; set; } = new();
    public List<VaccinationRecord> Records { get; set; } = new();
}

public class VaccinationFormViewModel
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
    public DateTime DateAdministered { get; set; } = DateTime.Today;

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz Tarihi (Opsiyonel)")]
    public DateTime? NextDueDate { get; set; }

    [Display(Name = "Uygulayan Veteriner (Opsiyonel)")]
    public int? VeterinarianId { get; set; }

    [StringLength(500, ErrorMessage = "Notlar en fazla 500 karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }

    public List<SelectListItem> PetOptions { get; set; } = new();
    public List<SelectListItem> VeterinarianOptions { get; set; } = new();
}
