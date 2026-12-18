using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Entities;
using VetClinicSystem.Models.ViewModels;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

[Authorize]
public class PetsController : Controller
{
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private const long MaxPhotoBytes = 5 * 1024 * 1024; // 5 MB

    private readonly ApplicationDbContext _context;
    private readonly VaccinationService _vaccinationService;
    private readonly IWebHostEnvironment _env;

    public PetsController(
        ApplicationDbContext context,
        VaccinationService vaccinationService,
        IWebHostEnvironment env)
    {
        _context = context;
        _vaccinationService = vaccinationService;
        _env = env;
    }

    public async Task<IActionResult> Index()
    {
        var currentUserId = GetCurrentUserId();
        var isAdminOrVet = User.IsInRole("Admin") || User.IsInRole("Veteriner");

        IQueryable<Pet> query = _context.Pets
            .Include(p => p.Owner)
            .Include(p => p.VaccinationRecords);

        if (!isAdminOrVet)
        {
            query = query.Where(p => p.OwnerId == currentUserId);
        }

        var pets = await query
            .OrderBy(p => p.Name)
            .ToListAsync();

        return View(pets);
    }

    public async Task<IActionResult> Details(int id)
    {
        var currentUserId = GetCurrentUserId();
        var isAdminOrVet = User.IsInRole("Admin") || User.IsInRole("Veteriner");

        var pet = await _context.Pets
            .Include(p => p.Owner)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pet is null)
        {
            return NotFound();
        }

        // IDOR koruması
        if (!isAdminOrVet && pet.OwnerId != currentUserId)
        {
            return Forbid();
        }

        var scheduleResult = await _vaccinationService.GetPetVaccinationScheduleAsync(
            currentUserId, isAdminOrVet, petId: pet.Id);

        var recentAppointments = await _context.Appointments
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
            .Where(a => a.PetId == pet.Id)
            .OrderByDescending(a => a.AppointmentDate)
            .Take(10)
            .ToListAsync();

        var model = new PetDetailsViewModel
        {
            Pet = pet,
            VaccinationSchedule = scheduleResult.Data,
            RecentAppointments = recentAppointments
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new PetFormViewModel
        {
            BirthDate = DateTime.Today.AddYears(-1),
            WeightKg = 4.0
        };

        if (User.IsInRole("Admin"))
        {
            model.OwnerOptions = await GetOwnerSelectListAsync();
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PetFormViewModel model)
    {
        var currentUserId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");

        if (model.BirthDate.Date > DateTime.Today)
        {
            ModelState.AddModelError(nameof(model.BirthDate), "Doğum tarihi bugünden ileri bir tarih olamaz.");
        }

        ValidatePhoto(model.Photo);

        string resolvedOwnerId;
        if (isAdmin && !string.IsNullOrWhiteSpace(model.OwnerId))
        {
            bool ownerExists = await _context.Users.AnyAsync(u => u.Id == model.OwnerId);
            if (!ownerExists)
            {
                ModelState.AddModelError(nameof(model.OwnerId), "Seçilen sahip hesabı bulunamadı.");
            }
            resolvedOwnerId = model.OwnerId;
        }
        else if (isAdmin)
        {
            ModelState.AddModelError(nameof(model.OwnerId), "Hayvan sahibi seçimi zorunludur.");
            resolvedOwnerId = string.Empty;
        }
        else
        {
            // Üye veya diğer roller için formdan gelen OwnerId'ye asla güvenme
            resolvedOwnerId = currentUserId;
        }

        if (!ModelState.IsValid)
        {
            if (isAdmin)
            {
                model.OwnerOptions = await GetOwnerSelectListAsync(model.OwnerId);
            }
            return View(model);
        }

        string? photoPath = null;
        if (model.Photo is not null && model.Photo.Length > 0)
        {
            photoPath = await SavePhotoAsync(model.Photo);
        }

        var pet = new Pet
        {
            Name = model.Name.Trim(),
            Species = model.Species.Trim(),
            Breed = model.Breed.Trim(),
            BirthDate = model.BirthDate.Date,
            WeightKg = model.WeightKg,
            PhotoPath = photoPath,
            OwnerId = resolvedOwnerId
        };

        _context.Pets.Add(pet);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"\"{pet.Name}\" başarıyla eklendi.";
        return RedirectToAction(nameof(Details), new { id = pet.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var currentUserId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");

        var pet = await _context.Pets.FindAsync(id);
        if (pet is null)
        {
            return NotFound();
        }

        // IDOR koruması
        if (!isAdmin && pet.OwnerId != currentUserId)
        {
            return Forbid();
        }

        var model = new PetFormViewModel
        {
            Id = pet.Id,
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            BirthDate = pet.BirthDate,
            WeightKg = pet.WeightKg,
            ExistingPhotoPath = pet.PhotoPath,
            OwnerId = pet.OwnerId
        };

        if (isAdmin)
        {
            model.OwnerOptions = await GetOwnerSelectListAsync(pet.OwnerId);
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PetFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var currentUserId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");

        var pet = await _context.Pets.FindAsync(id);
        if (pet is null)
        {
            return NotFound();
        }

        // IDOR koruması
        if (!isAdmin && pet.OwnerId != currentUserId)
        {
            return Forbid();
        }

        if (model.BirthDate.Date > DateTime.Today)
        {
            ModelState.AddModelError(nameof(model.BirthDate), "Doğum tarihi bugünden ileri bir tarih olamaz.");
        }

        ValidatePhoto(model.Photo);

        if (isAdmin && !string.IsNullOrWhiteSpace(model.OwnerId))
        {
            bool ownerExists = await _context.Users.AnyAsync(u => u.Id == model.OwnerId);
            if (!ownerExists)
            {
                ModelState.AddModelError(nameof(model.OwnerId), "Seçilen sahip hesabı bulunamadı.");
            }
        }

        if (!ModelState.IsValid)
        {
            model.ExistingPhotoPath = pet.PhotoPath;
            if (isAdmin)
            {
                model.OwnerOptions = await GetOwnerSelectListAsync(model.OwnerId ?? pet.OwnerId);
            }
            return View(model);
        }

        if (model.Photo is not null && model.Photo.Length > 0)
        {
            var oldPhotoPath = pet.PhotoPath;
            pet.PhotoPath = await SavePhotoAsync(model.Photo);
            DeletePhysicalPhotoIfSafe(oldPhotoPath);
        }

        pet.Name = model.Name.Trim();
        pet.Species = model.Species.Trim();
        pet.Breed = model.Breed.Trim();
        pet.BirthDate = model.BirthDate.Date;
        pet.WeightKg = model.WeightKg;

        if (isAdmin && !string.IsNullOrWhiteSpace(model.OwnerId))
        {
            pet.OwnerId = model.OwnerId;
        }

        await _context.SaveChangesAsync();

        TempData["Success"] = $"\"{pet.Name}\" bilgileri güncellendi.";
        return RedirectToAction(nameof(Details), new { id = pet.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var currentUserId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");

        var pet = await _context.Pets
            .Include(p => p.Owner)
            .Include(p => p.Appointments)
            .Include(p => p.VaccinationRecords)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pet is null)
        {
            return NotFound();
        }

        // IDOR koruması
        if (!isAdmin && pet.OwnerId != currentUserId)
        {
            return Forbid();
        }

        return View(pet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var currentUserId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");

        var pet = await _context.Pets.FindAsync(id);
        if (pet is null)
        {
            return NotFound();
        }

        // IDOR koruması
        if (!isAdmin && pet.OwnerId != currentUserId)
        {
            return Forbid();
        }

        bool hasAppointments = await _context.Appointments.AnyAsync(a => a.PetId == id);
        if (hasAppointments)
        {
            TempData["Error"] = $"\"{pet.Name}\" adına kayıtlı randevular bulunduğu için silinemez. Önce ilişkili randevuların kaldırılması gerekir.";
            return RedirectToAction(nameof(Index));
        }

        var oldPhotoPath = pet.PhotoPath;

        try
        {
            _context.Pets.Remove(pet);
            await _context.SaveChangesAsync();
            DeletePhysicalPhotoIfSafe(oldPhotoPath);
            TempData["Success"] = $"\"{pet.Name}\" başarıyla silindi.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = $"\"{pet.Name}\" ilişkili kayıtlar nedeniyle silinemedi.";
        }

        return RedirectToAction(nameof(Index));
    }

    private string GetCurrentUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    }

    private void ValidatePhoto(IFormFile? photo)
    {
        if (photo is null || photo.Length == 0)
        {
            return;
        }

        if (photo.Length > MaxPhotoBytes)
        {
            ModelState.AddModelError(nameof(PetFormViewModel.Photo), "Fotoğraf boyutu en fazla 5 MB olabilir.");
        }

        var ext = Path.GetExtension(photo.FileName).ToLowerInvariant();
        if (string.IsNullOrEmpty(ext) || !AllowedExtensions.Contains(ext))
        {
            ModelState.AddModelError(nameof(PetFormViewModel.Photo), "Sadece .jpg, .jpeg, .png veya .webp formatında fotoğraf yükleyebilirsiniz.");
        }
    }

    private async Task<string> SavePhotoAsync(IFormFile photo)
    {
        var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "pets");
        Directory.CreateDirectory(uploadsFolder);

        var ext = Path.GetExtension(photo.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid()}{ext}";
        var fullPath = Path.Combine(uploadsFolder, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await photo.CopyToAsync(stream);

        return $"/uploads/pets/{fileName}";
    }

    private void DeletePhysicalPhotoIfSafe(string? photoPath)
    {
        if (string.IsNullOrWhiteSpace(photoPath) || !photoPath.StartsWith("/uploads/pets/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var fileName = Path.GetFileName(photoPath);
        var fullPath = Path.Combine(_env.WebRootPath, "uploads", "pets", fileName);
        if (System.IO.File.Exists(fullPath))
        {
            System.IO.File.Delete(fullPath);
        }
    }

    private async Task<List<SelectListItem>> GetOwnerSelectListAsync(string? selectedOwnerId = null)
    {
        var users = await _context.Users
            .OrderBy(u => u.FullName)
            .ToListAsync();

        return users.Select(u => new SelectListItem
        {
            Value = u.Id,
            Text = $"{u.FullName} ({u.Email})",
            Selected = u.Id == selectedOwnerId
        }).ToList();
    }
}
