using VetClinicSystem.Models.Entities;

namespace VetClinicSystem.Models.ViewModels;

public class HomeViewModel
{
    public Clinic? Clinic { get; set; }
    public List<Service> ActiveServices { get; set; } = new();
    public List<Veterinarian> ActiveVeterinarians { get; set; } = new();
}
