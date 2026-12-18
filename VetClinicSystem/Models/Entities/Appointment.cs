using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models.Entities;

public class Appointment
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Display(Name = "Hizmet")]
    public int ServiceId { get; set; }

    [Required(ErrorMessage = "Hayvan sahibi zorunludur.")]
    [Display(Name = "Hayvan Sahibi")]
    public string OwnerId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Randevu tarihi ve saati zorunludur.")]
    [Display(Name = "Randevu Tarihi ve Saati")]
    public DateTime AppointmentDate { get; set; }

    [Range(10, 480, ErrorMessage = "Süre 10 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (Dakika)")]
    public int DurationMinutes { get; set; }

    [Range(0, 100000, ErrorMessage = "Ücret 0 ile 100.000 TL arasında olmalıdır.")]
    [Display(Name = "Ücret (TL)")]
    public decimal Price { get; set; }

    [Display(Name = "Durum")]
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Bekliyor;

    [StringLength(500, ErrorMessage = "Sahip notu en fazla 500 karakter olabilir.")]
    [Display(Name = "Sahip Notu")]
    public string? OwnerNotes { get; set; }

    [StringLength(1000, ErrorMessage = "Muayene notu en fazla 1000 karakter olabilir.")]
    [Display(Name = "Muayene Notu")]
    public string? ExaminationNotes { get; set; }

    [Display(Name = "Oluşturulma Tarihi")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public Pet? Pet { get; set; }
    public Veterinarian? Veterinarian { get; set; }
    public Service? Service { get; set; }
    public ApplicationUser? Owner { get; set; }
}
