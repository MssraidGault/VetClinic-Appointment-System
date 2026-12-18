using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Entities;
using VetClinicSystem.Models.ViewModels;

namespace VetClinicSystem.Controllers;

[Authorize]
public class VaccinationsController : Controller
{
    private readonly ApplicationDbContext _context;

    public VaccinationsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(int? petId = null)
    {
        var currentUserId = GetCurrentUserId();
        var isAdminOrVet = IsAdminOrVet();

        if (petId.HasValue)
        {
            var pet = await _context.Pets.FindAsync(petId.Value);
            if (pet is null)
            {
                return NotFound();
            }

            // IDOR koruması
            if (!isAdminOrVet && pet.OwnerId != currentUserId)
            {
                return Forbid();
            }
        }

        IQueryable<VaccinationRecord> query = _context.VaccinationRecords
            .Include(vr => vr.Pet)
                .ThenInclude(p => p!.Owner)
            .Include(vr => vr.Veterinarian);

        if (!isAdminOrVet)
        {
            query = query.Where(vr => vr.Pet != null && vr.Pet.OwnerId == currentUserId);
        }

        if (petId.HasValue)
        {
            query = query.Where(vr => vr.PetId == petId.Value);
        }

        var records = await query
            .OrderByDescending(vr => vr.DateAdministered)
            .ToListAsync();

        var model = new VaccinationIndexViewModel
        {
            SelectedPetId = petId,
            PetFilterOptions = await GetPetSelectListAsync(currentUserId, isAdminOrVet, petId),
            Records = records
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? petId = null)
    {
        var currentUserId = GetCurrentUserId();
        var isAdminOrVet = IsAdminOrVet();

        if (petId.HasValue)
        {
            var pet = await _context.Pets.FindAsync(petId.Value);
            if (pet is null)
            {
                return NotFound();
            }

            if (!isAdminOrVet && pet.OwnerId != currentUserId)
            {
                return Forbid();
            }
        }

        var petOptions = await GetPetSelectListAsync(currentUserId, isAdminOrVet, petId);
        if (!isAdminOrVet && petOptions.Count == 0)
        {
            TempData["Error"] = "Aşı kaydı eklemek için önce bir evcil hayvan kaydetmelisiniz.";
            return RedirectToAction("Create", "Pets");
        }

        var model = new VaccinationFormViewModel
        {
            PetId = petId ?? 0,
            DateAdministered = DateTime.Today,
            PetOptions = petOptions,
            VeterinarianOptions = await GetVeterinarianSelectListAsync()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VaccinationFormViewModel model)
    {
        var currentUserId = GetCurrentUserId();
        var isAdminOrVet = IsAdminOrVet();

        var pet = await _context.Pets.FindAsync(model.PetId);
        if (pet is null)
        {
            ModelState.AddModelError(nameof(model.PetId), "Geçerli bir evcil hayvan seçiniz.");
        }
        else if (!isAdminOrVet && pet.OwnerId != currentUserId)
        {
            // IDOR koruması
            return Forbid();
        }

        if (model.NextDueDate.HasValue && model.NextDueDate.Value.Date < model.DateAdministered.Date)
        {
            ModelState.AddModelError(nameof(model.NextDueDate), "Sonraki doz tarihi uygulama tarihinden önce olamaz.");
        }

        if (!ModelState.IsValid)
        {
            model.PetOptions = await GetPetSelectListAsync(currentUserId, isAdminOrVet, model.PetId);
            model.VeterinarianOptions = await GetVeterinarianSelectListAsync(model.VeterinarianId);
            return View(model);
        }

        var record = new VaccinationRecord
        {
            PetId = model.PetId,
            VaccineName = model.VaccineName.Trim(),
            DateAdministered = model.DateAdministered.Date,
            NextDueDate = model.NextDueDate?.Date,
            VeterinarianId = model.VeterinarianId,
            Notes = string.IsNullOrWhiteSpace(model.Notes) ? null : model.Notes.Trim()
        };

        _context.VaccinationRecords.Add(record);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"\"{record.VaccineName}\" aşı kaydı başarıyla eklendi.";
        return RedirectToAction(nameof(Index), new { petId = record.PetId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var currentUserId = GetCurrentUserId();
        var isAdminOrVet = IsAdminOrVet();

        var record = await _context.VaccinationRecords
            .Include(vr => vr.Pet)
            .FirstOrDefaultAsync(vr => vr.Id == id);

        if (record is null)
        {
            return NotFound();
        }

        // IDOR koruması
        if (!isAdminOrVet && record.Pet?.OwnerId != currentUserId)
        {
            return Forbid();
        }

        var model = new VaccinationFormViewModel
        {
            Id = record.Id,
            PetId = record.PetId,
            VaccineName = record.VaccineName,
            DateAdministered = record.DateAdministered,
            NextDueDate = record.NextDueDate,
            VeterinarianId = record.VeterinarianId,
            Notes = record.Notes,
            PetOptions = await GetPetSelectListAsync(currentUserId, isAdminOrVet, record.PetId),
            VeterinarianOptions = await GetVeterinarianSelectListAsync(record.VeterinarianId)
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VaccinationFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var currentUserId = GetCurrentUserId();
        var isAdminOrVet = IsAdminOrVet();

        var record = await _context.VaccinationRecords
            .Include(vr => vr.Pet)
            .FirstOrDefaultAsync(vr => vr.Id == id);

        if (record is null)
        {
            return NotFound();
        }

        // IDOR koruması: mevcut kayıt sahipliği
        if (!isAdminOrVet && record.Pet?.OwnerId != currentUserId)
        {
            return Forbid();
        }

        var targetPet = await _context.Pets.FindAsync(model.PetId);
        if (targetPet is null)
        {
            ModelState.AddModelError(nameof(model.PetId), "Geçerli bir evcil hayvan seçiniz.");
        }
        else if (!isAdminOrVet && targetPet.OwnerId != currentUserId)
        {
            // IDOR koruması: hedef hayvan sahipliği
            return Forbid();
        }

        if (model.NextDueDate.HasValue && model.NextDueDate.Value.Date < model.DateAdministered.Date)
        {
            ModelState.AddModelError(nameof(model.NextDueDate), "Sonraki doz tarihi uygulama tarihinden önce olamaz.");
        }

        if (!ModelState.IsValid)
        {
            model.PetOptions = await GetPetSelectListAsync(currentUserId, isAdminOrVet, model.PetId);
            model.VeterinarianOptions = await GetVeterinarianSelectListAsync(model.VeterinarianId);
            return View(model);
        }

        record.PetId = model.PetId;
        record.VaccineName = model.VaccineName.Trim();
        record.DateAdministered = model.DateAdministered.Date;
        record.NextDueDate = model.NextDueDate?.Date;
        record.VeterinarianId = model.VeterinarianId;
        record.Notes = string.IsNullOrWhiteSpace(model.Notes) ? null : model.Notes.Trim();

        await _context.SaveChangesAsync();

        TempData["Success"] = $"\"{record.VaccineName}\" aşı kaydı güncellendi.";
        return RedirectToAction(nameof(Index), new { petId = record.PetId });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var currentUserId = GetCurrentUserId();
        var isAdminOrVet = IsAdminOrVet();

        var record = await _context.VaccinationRecords
            .Include(vr => vr.Pet)
            .Include(vr => vr.Veterinarian)
            .FirstOrDefaultAsync(vr => vr.Id == id);

        if (record is null)
        {
            return NotFound();
        }

        // IDOR koruması
        if (!isAdminOrVet && record.Pet?.OwnerId != currentUserId)
        {
            return Forbid();
        }

        return View(record);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var currentUserId = GetCurrentUserId();
        var isAdminOrVet = IsAdminOrVet();

        var record = await _context.VaccinationRecords
            .Include(vr => vr.Pet)
            .FirstOrDefaultAsync(vr => vr.Id == id);

        if (record is null)
        {
            return NotFound();
        }

        // IDOR koruması
        if (!isAdminOrVet && record.Pet?.OwnerId != currentUserId)
        {
            return Forbid();
        }

        var petId = record.PetId;
        var vaccineName = record.VaccineName;

        _context.VaccinationRecords.Remove(record);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"\"{vaccineName}\" aşı kaydı silindi.";
        return RedirectToAction(nameof(Index), new { petId });
    }

    private string GetCurrentUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    }

    private bool IsAdminOrVet()
    {
        return User.IsInRole("Admin") || User.IsInRole("Veteriner");
    }

    private async Task<List<SelectListItem>> GetPetSelectListAsync(string currentUserId, bool isAdminOrVet, int? selectedPetId)
    {
        IQueryable<Pet> query = _context.Pets.Include(p => p.Owner);
        if (!isAdminOrVet)
        {
            query = query.Where(p => p.OwnerId == currentUserId);
        }

        var pets = await query.OrderBy(p => p.Name).ToListAsync();
        return pets.Select(p => new SelectListItem
        {
            Value = p.Id.ToString(),
            Text = isAdminOrVet
                ? $"{p.Name} ({p.Species}) - {p.Owner?.FullName}"
                : $"{p.Name} ({p.Species})",
            Selected = selectedPetId.HasValue && p.Id == selectedPetId.Value
        }).ToList();
    }

    private async Task<List<SelectListItem>> GetVeterinarianSelectListAsync(int? selectedVetId = null)
    {
        var vets = await _context.Veterinarians
            .OrderBy(v => v.FullName)
            .ToListAsync();

        return vets.Select(v => new SelectListItem
        {
            Value = v.Id.ToString(),
            Text = $"{v.Title} {v.FullName}",
            Selected = selectedVetId.HasValue && v.Id == selectedVetId.Value
        }).ToList();
    }
}
