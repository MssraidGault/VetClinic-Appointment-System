using System.ComponentModel.DataAnnotations;
using VetClinicSystem.Models.DTOs;
using VetClinicSystem.Models.Entities;

namespace VetClinicSystem.Models.ViewModels;

public class VetPanelDashboardViewModel
{
    public Veterinarian Veterinarian { get; set; } = null!;
    public AppointmentStatus? SelectedStatus { get; set; }
    public List<Appointment> Appointments { get; set; } = new();
}

public class ExaminationNoteViewModel
{
    public int AppointmentId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string PetSpecies { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public DateTime AppointmentDate { get; set; }
    public AppointmentStatus CurrentStatus { get; set; }
    public string? OwnerNotes { get; set; }

    [Required(ErrorMessage = "Muayene notu zorunludur.")]
    [StringLength(1000, ErrorMessage = "Muayene notu en fazla 1000 karakter olabilir.")]
    [Display(Name = "Muayene Notu")]
    public string ExaminationNotes { get; set; } = string.Empty;
}

public class AddVaccinationViewModel
{
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public string Breed { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;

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

    [StringLength(500, ErrorMessage = "Notlar en fazla 500 karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }

    public VaccinationScheduleDto? ExistingSchedule { get; set; }
}
