namespace VetClinicSystem.Models.DTOs;

public class VaccinationItemDto
{
    public int Id { get; set; }
    public string VaccineName { get; set; } = string.Empty;
    public DateTime DateAdministered { get; set; }
    public DateTime? NextDueDate { get; set; }
    public string? Notes { get; set; }
    public string? VeterinarianName { get; set; }
    public string Status { get; set; } = "Tamamlandı";
}

public class VaccinationScheduleDto
{
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public string Breed { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public List<VaccinationItemDto> PastVaccinations { get; set; } = new();
    public List<VaccinationItemDto> UpcomingVaccinations { get; set; } = new();
}
