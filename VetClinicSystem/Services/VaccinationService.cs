using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.DTOs;
using VetClinicSystem.Models.Entities;

namespace VetClinicSystem.Services;

public class VaccinationService
{
    private readonly ApplicationDbContext _context;

    public VaccinationService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceResult<VaccinationScheduleDto>> GetPetVaccinationScheduleAsync(
        string? ownerId,
        bool isAdminOrVet,
        int? petId = null,
        string? petName = null)
    {
        if (!petId.HasValue && string.IsNullOrWhiteSpace(petName))
        {
            return ServiceResult<VaccinationScheduleDto>.Fail("Evcil hayvan ID veya adı belirtilmelidir.");
        }

        IQueryable<Pet> query = _context.Pets
            .Include(p => p.Owner)
            .Include(p => p.VaccinationRecords)
                .ThenInclude(vr => vr.Veterinarian);

        // IDOR / Sahiplik Koruması
        if (!isAdminOrVet)
        {
            if (string.IsNullOrWhiteSpace(ownerId))
            {
                return ServiceResult<VaccinationScheduleDto>.Forbidden("Bu işlem için giriş yapmanız gerekmektedir.");
            }

            query = query.Where(p => p.OwnerId == ownerId);
        }

        if (petId.HasValue)
        {
            query = query.Where(p => p.Id == petId.Value);
        }
        else if (!string.IsNullOrWhiteSpace(petName))
        {
            var normalizedName = petName.Trim().ToLower();
            query = query.Where(p => p.Name.ToLower() == normalizedName);
        }

        var pet = await query.FirstOrDefaultAsync();
        if (pet is null)
        {
            return ServiceResult<VaccinationScheduleDto>.NotFound("Evcil hayvan bulunamadı.");
        }

        var today = DateTime.Today;

        var pastVaccinations = pet.VaccinationRecords
            .OrderByDescending(vr => vr.DateAdministered)
            .Select(vr => new VaccinationItemDto
            {
                Id = vr.Id,
                VaccineName = vr.VaccineName,
                DateAdministered = vr.DateAdministered,
                NextDueDate = vr.NextDueDate,
                Notes = vr.Notes,
                VeterinarianName = vr.Veterinarian is null
                    ? null
                    : $"{vr.Veterinarian.Title} {vr.Veterinarian.FullName}".Trim(),
                Status = vr.NextDueDate.HasValue && vr.NextDueDate.Value.Date < today
                    ? "Gecikmiş"
                    : "Tamamlandı"
            })
            .ToList();

        var upcomingVaccinations = pet.VaccinationRecords
            .Where(vr => vr.NextDueDate.HasValue && vr.NextDueDate.Value.Date >= today)
            .OrderBy(vr => vr.NextDueDate!.Value)
            .Select(vr => new VaccinationItemDto
            {
                Id = vr.Id,
                VaccineName = vr.VaccineName,
                DateAdministered = vr.DateAdministered,
                NextDueDate = vr.NextDueDate,
                Notes = vr.Notes,
                VeterinarianName = vr.Veterinarian is null
                    ? null
                    : $"{vr.Veterinarian.Title} {vr.Veterinarian.FullName}".Trim(),
                Status = "Yaklaşan"
            })
            .ToList();

        var schedule = new VaccinationScheduleDto
        {
            PetId = pet.Id,
            PetName = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            OwnerName = pet.Owner?.FullName ?? string.Empty,
            PastVaccinations = pastVaccinations,
            UpcomingVaccinations = upcomingVaccinations
        };

        return ServiceResult<VaccinationScheduleDto>.Ok(schedule);
    }
}
