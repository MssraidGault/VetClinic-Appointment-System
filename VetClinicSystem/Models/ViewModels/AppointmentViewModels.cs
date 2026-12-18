using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinicSystem.Models.Entities;

namespace VetClinicSystem.Models.ViewModels;

public class AppointmentIndexViewModel
{
    public AppointmentStatus? SelectedStatus { get; set; }
    public List<Appointment> Appointments { get; set; } = new();
}

public class AppointmentFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir evcil hayvan seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int ServiceId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir veteriner hekim seçiniz.")]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Randevu Tarihi")]
    public DateTime Date { get; set; } = DateTime.Today.AddDays(1);

    [Required(ErrorMessage = "Randevu saati zorunludur.")]
    [Display(Name = "Randevu Saati")]
    public TimeSpan Time { get; set; } = new TimeSpan(10, 0, 0);

    [StringLength(500, ErrorMessage = "Sahip notu en fazla 500 karakter olabilir.")]
    [Display(Name = "Notunuz (Opsiyonel)")]
    public string? OwnerNotes { get; set; }

    public List<SelectListItem> PetOptions { get; set; } = new();
    public List<SelectListItem> ServiceOptions { get; set; } = new();
    public List<SelectListItem> VeterinarianOptions { get; set; } = new();
}
