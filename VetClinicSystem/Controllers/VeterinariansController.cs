using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Entities;
using VetClinicSystem.Models.ViewModels;

namespace VetClinicSystem.Controllers;

[Authorize(Roles = "Admin")]
public class VeterinariansController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinariansController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var vets = await _context.Veterinarians
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.Service)
            .Include(v => v.Availabilities)
            .OrderBy(v => v.FullName)
            .ToListAsync();

        return View(vets);
    }

    public async Task<IActionResult> Details(int id)
    {
        var vet = await _context.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.Service)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet is null)
        {
            return NotFound();
        }

        vet.Availabilities = vet.Availabilities
            .OrderBy(a => a.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)a.DayOfWeek)
            .ThenBy(a => a.StartTime)
            .ToList();

        return View(vet);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new VeterinarianFormViewModel
        {
            Title = "Vet. Hek.",
            IsActive = true,
            AvailableServices = await _context.Services.OrderBy(s => s.Name).ToListAsync()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinarianFormViewModel model)
    {
        if (model.CreateUserAccount)
        {
            if (string.IsNullOrWhiteSpace(model.AccountEmail))
            {
                ModelState.AddModelError(nameof(model.AccountEmail), "Hesap oluşturmak için e-posta adresi zorunludur.");
            }
            if (string.IsNullOrWhiteSpace(model.AccountPassword) || model.AccountPassword.Length < 3)
            {
                ModelState.AddModelError(nameof(model.AccountPassword), "Hesap şifresi en az 3 karakter olmalıdır.");
            }
        }

        if (!ModelState.IsValid)
        {
            model.AvailableServices = await _context.Services.OrderBy(s => s.Name).ToListAsync();
            return View(model);
        }

        var clinic = await _context.Clinics.OrderBy(c => c.Id).FirstOrDefaultAsync();
        if (clinic is null)
        {
            TempData["Error"] = "Klinik kaydı bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        string? createdUserId = null;

        if (model.CreateUserAccount)
        {
            var email = model.AccountEmail!.Trim();
            var existingUser = await _userManager.FindByEmailAsync(email);
            if (existingUser is not null)
            {
                ModelState.AddModelError(nameof(model.AccountEmail), "Bu e-posta adresi zaten kullanımda.");
                model.AvailableServices = await _context.Services.OrderBy(s => s.Name).ToListAsync();
                return View(model);
            }

            var newUser = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = model.FullName.Trim(),
                EmailConfirmed = true
            };

            var createUserResult = await _userManager.CreateAsync(newUser, model.AccountPassword!);
            if (!createUserResult.Succeeded)
            {
                foreach (var err in createUserResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, err.Description);
                }
                model.AvailableServices = await _context.Services.OrderBy(s => s.Name).ToListAsync();
                return View(model);
            }

            await _userManager.AddToRoleAsync(newUser, "Veteriner");
            createdUserId = newUser.Id;
        }

        var vet = new Veterinarian
        {
            FullName = model.FullName.Trim(),
            Title = model.Title.Trim(),
            Specialty = model.Specialty.Trim(),
            Bio = string.IsNullOrWhiteSpace(model.Bio) ? null : model.Bio.Trim(),
            Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim(),
            IsActive = model.IsActive,
            ClinicId = clinic.Id,
            UserId = createdUserId
        };

        _context.Veterinarians.Add(vet);
        await _context.SaveChangesAsync();

        if (model.SelectedServiceIds.Count > 0)
        {
            var validServiceIds = await _context.Services
                .Where(s => model.SelectedServiceIds.Contains(s.Id))
                .Select(s => s.Id)
                .ToListAsync();

            foreach (var serviceId in validServiceIds.Distinct())
            {
                _context.VeterinarianServices.Add(new VeterinarianService
                {
                    VeterinarianId = vet.Id,
                    ServiceId = serviceId
                });
            }

            await _context.SaveChangesAsync();
        }

        TempData["Success"] = $"{vet.Title} {vet.FullName} başarıyla eklendi. Müsaitlik saatlerini detay sayfasından tanımlayabilirsiniz.";
        return RedirectToAction(nameof(Details), new { id = vet.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var vet = await _context.Veterinarians
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet is null)
        {
            return NotFound();
        }

        var model = new VeterinarianFormViewModel
        {
            Id = vet.Id,
            FullName = vet.FullName,
            Title = vet.Title,
            Specialty = vet.Specialty,
            Bio = vet.Bio,
            Phone = vet.Phone,
            IsActive = vet.IsActive,
            UserId = vet.UserId,
            LinkedUserEmail = vet.User?.Email,
            SelectedServiceIds = vet.VeterinarianServices.Select(vs => vs.ServiceId).ToList(),
            AvailableServices = await _context.Services.OrderBy(s => s.Name).ToListAsync()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinarianFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var vet = await _context.Veterinarians
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            model.LinkedUserEmail = vet.User?.Email;
            model.AvailableServices = await _context.Services.OrderBy(s => s.Name).ToListAsync();
            return View(model);
        }

        vet.FullName = model.FullName.Trim();
        vet.Title = model.Title.Trim();
        vet.Specialty = model.Specialty.Trim();
        vet.Bio = string.IsNullOrWhiteSpace(model.Bio) ? null : model.Bio.Trim();
        vet.Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim();
        vet.IsActive = model.IsActive;

        // Hizmet eşleştirmelerini güncelle
        var selectedIds = model.SelectedServiceIds.Distinct().ToHashSet();
        var toRemove = vet.VeterinarianServices.Where(vs => !selectedIds.Contains(vs.ServiceId)).ToList();
        _context.VeterinarianServices.RemoveRange(toRemove);

        var existingIds = vet.VeterinarianServices.Select(vs => vs.ServiceId).ToHashSet();
        var validServiceIds = await _context.Services
            .Where(s => selectedIds.Contains(s.Id) && !existingIds.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync();

        foreach (var serviceId in validServiceIds)
        {
            _context.VeterinarianServices.Add(new VeterinarianService
            {
                VeterinarianId = vet.Id,
                ServiceId = serviceId
            });
        }

        await _context.SaveChangesAsync();

        TempData["Success"] = $"{vet.Title} {vet.FullName} bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult ManageAvailability(int id)
    {
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAvailability(AvailabilityInputViewModel model)
    {
        var vetExists = await _context.Veterinarians.AnyAsync(v => v.Id == model.VeterinarianId);
        if (!vetExists)
        {
            return NotFound();
        }

        if (model.EndTime <= model.StartTime)
        {
            TempData["Error"] = "Bitiş saati başlangıç saatinden sonra olmalıdır.";
            return RedirectToAction(nameof(Details), new { id = model.VeterinarianId });
        }

        var existingSameDay = await _context.VeterinarianAvailabilities
            .Where(a => a.VeterinarianId == model.VeterinarianId && a.DayOfWeek == model.DayOfWeek)
            .ToListAsync();

        bool overlaps = existingSameDay.Any(a => a.StartTime < model.EndTime && model.StartTime < a.EndTime);
        if (overlaps)
        {
            TempData["Error"] = $"{TurkishDateHelper.GetDayName(model.DayOfWeek)} günü için çakışan bir müsaitlik aralığı zaten tanımlı.";
            return RedirectToAction(nameof(Details), new { id = model.VeterinarianId });
        }

        var availability = new VeterinarianAvailability
        {
            VeterinarianId = model.VeterinarianId,
            DayOfWeek = model.DayOfWeek,
            StartTime = model.StartTime,
            EndTime = model.EndTime,
            IsActive = model.IsActive
        };

        _context.VeterinarianAvailabilities.Add(availability);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"{TurkishDateHelper.GetDayName(model.DayOfWeek)} ({model.StartTime:hh\\:mm} - {model.EndTime:hh\\:mm}) müsaitlik kaydı eklendi.";
        return RedirectToAction(nameof(Details), new { id = model.VeterinarianId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAvailability(int availabilityId, int veterinarianId)
    {
        var availability = await _context.VeterinarianAvailabilities
            .FirstOrDefaultAsync(a => a.Id == availabilityId && a.VeterinarianId == veterinarianId);

        if (availability is null)
        {
            TempData["Error"] = "Müsaitlik kaydı bulunamadı.";
            return RedirectToAction(nameof(Details), new { id = veterinarianId });
        }

        _context.VeterinarianAvailabilities.Remove(availability);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Müsaitlik kaydı silindi.";
        return RedirectToAction(nameof(Details), new { id = veterinarianId });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var vet = await _context.Veterinarians
            .Include(v => v.Appointments)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet is null)
        {
            return NotFound();
        }

        return View(vet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var vet = await _context.Veterinarians.FindAsync(id);
        if (vet is null)
        {
            return NotFound();
        }

        bool hasAppointments = await _context.Appointments.AnyAsync(a => a.VeterinarianId == id);
        if (hasAppointments)
        {
            TempData["Error"] = $"{vet.Title} {vet.FullName} adına kayıtlı randevular bulunduğu için silinemez. Bunun yerine hekimi pasif duruma alabilirsiniz.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            _context.Veterinarians.Remove(vet);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"{vet.Title} {vet.FullName} başarıyla silindi.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = $"{vet.Title} {vet.FullName} ilişkili kayıtlar nedeniyle silinemedi.";
        }

        return RedirectToAction(nameof(Index));
    }
}
