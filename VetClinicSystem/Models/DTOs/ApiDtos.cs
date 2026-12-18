using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models.DTOs;

public class VeterinarianServiceSummaryDto
{
    public int ServiceId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
}

public class VeterinarianAvailabilitySummaryDto
{
    public DayOfWeek DayOfWeek { get; set; }
    public string DayName { get; set; } = string.Empty;
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
}

public class VeterinarianDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public string? Phone { get; set; }
    public List<VeterinarianServiceSummaryDto> Services { get; set; } = new();
    public List<VeterinarianAvailabilitySummaryDto> Availabilities { get; set; } = new();
}

public class ServiceReportDto
{
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public int TotalAppointments { get; set; }
    public int PendingCount { get; set; }
    public int ApprovedCount { get; set; }
    public int CompletedCount { get; set; }
    public int CancelledOrRejectedCount { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal CompletedRevenue { get; set; }
}

public class ServiceSummaryReportResponseDto
{
    public string? From { get; set; }
    public string? To { get; set; }
    public int GrandTotalAppointments { get; set; }
    public decimal GrandTotalRevenue { get; set; }
    public decimal GrandCompletedRevenue { get; set; }
    public List<ServiceReportDto> Services { get; set; } = new();
}

public class CreateAppointmentApiDto
{
    [Required(ErrorMessage = "Evcil hayvan ID zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir evcil hayvan ID giriniz.")]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Hizmet ID zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hizmet ID giriniz.")]
    public int ServiceId { get; set; }

    [Required(ErrorMessage = "Veteriner ID zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner ID giriniz.")]
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Randevu tarih ve saati zorunludur.")]
    public DateTime AppointmentDate { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
    public string? OwnerNotes { get; set; }
}

public class AppointmentResponseDto
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public int VeterinarianId { get; set; }
    public string VeterinarianName { get; set; } = string.Empty;
    public DateTime AppointmentDate { get; set; }
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? OwnerNotes { get; set; }
    public DateTime CreatedAt { get; set; }
}
