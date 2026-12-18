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
public class AppointmentsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly AppointmentService _appointmentService;

    public AppointmentsController(
        ApplicationDbContext context,
        AppointmentService appointmentService)
    {
        _context = context;
        _appointmentService = appointmentService;
    }

    public async Task<IActionResult> Index(AppointmentStatus? status = null)
    {
        var currentUserId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        var isVet = User.IsInRole("Veteriner");

        IQueryable<Appointment> query = _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Owner)
            .Include(a => a.Veterinarian)
            .Include(a => a.Service);

        if (isAdmin)
        {
            // Admin tüm randevuları görür
        }
        else if (isVet)
        {
            query = query.Where(a => a.Veterinarian != null && a.Veterinarian.UserId == currentUserId);
        }
        else
        {
            query = query.Where(a => a.OwnerId == currentUserId);
        }

        if (status.HasValue)
        {
            query = query.Where(a => a.Status == status.Value);
        }

        var appointments = await query
            .OrderByDescending(a => a.AppointmentDate)
            .ToListAsync();

        var model = new AppointmentIndexViewModel
        {
            SelectedStatus = status,
            Appointments = appointments
        };

        return View(model);
    }

    public async Task<IActionResult> Details(int id)
    {
        var currentUserId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        var isVet = User.IsInRole("Veteriner");

        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Owner)
            .Include(a => a.Veterinarian)
            .Include(a => a.Service)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment is null)
        {
            return NotFound();
        }

        // IDOR koruması
        if (!isAdmin)
        {
            if (isVet)
            {
                if (appointment.Veterinarian?.UserId != currentUserId)
                {
                    return Forbid();
                }
            }
            else if (appointment.OwnerId != currentUserId)
            {
                return Forbid();
            }
        }

        return View(appointment);
    }

    [HttpGet]
    public async Task<IActionResult> GetAvailableSlots(int serviceId, DateTime date, int? veterinarianId = null)
    {
        var result = await _appointmentService.GetAvailableSlotsAsync(serviceId, date, veterinarianId);
        if (!result.Success)
        {
            return Json(new
            {
                success = false,
                error = result.ErrorMessage,
                slots = Array.Empty<object>()
            });
        }

        return Json(new
        {
            success = true,
            slots = result.Data
        });
    }

    [HttpGet]
    public async Task<IActionResult> GetVeterinariansByService(int serviceId)
    {
        if (serviceId <= 0)
        {
            return Json(Array.Empty<object>());
        }

        var vets = await _context.Veterinarians
            .AsNoTracking()
            .Where(v => v.IsActive && v.VeterinarianServices.Any(vs => vs.ServiceId == serviceId))
            .OrderBy(v => v.FullName)
            .Select(v => new
            {
                id = v.Id,
                text = (v.Title + " " + v.FullName).Trim()
            })
            .ToListAsync();

        return Json(vets);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? petId = null)
    {
        var currentUserId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");

        if (petId.HasValue && !isAdmin)
        {
            var pet = await _context.Pets.FindAsync(petId.Value);
            if (pet is not null && pet.OwnerId != currentUserId)
            {
                return Forbid();
            }
        }

        var clinic = await _context.Clinics.AsNoTracking().OrderBy(c => c.Id).FirstOrDefaultAsync();
        var closingTime = clinic?.ClosingTime ?? new TimeSpan(19, 0, 0);
        var defaultDate = DateTime.Today;

        if (DateTime.Now.TimeOfDay >= closingTime - TimeSpan.FromMinutes(30))
        {
            defaultDate = defaultDate.AddDays(1);
        }

        while (defaultDate.DayOfWeek == DayOfWeek.Saturday || defaultDate.DayOfWeek == DayOfWeek.Sunday)
        {
            defaultDate = defaultDate.AddDays(1);
        }

        var model = new AppointmentFormViewModel
        {
            PetId = petId ?? 0,
            Date = defaultDate,
            Time = new TimeSpan(10, 0, 0)
        };

        await PopulateFormOptionsAsync(model, isAdmin ? null : currentUserId);

        if (!isAdmin && model.PetOptions.Count == 0)
        {
            TempData["Error"] = "Randevu oluşturabilmek için önce bir evcil hayvan eklemelisiniz.";
            return RedirectToAction("Create", "Pets");
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentFormViewModel model)
    {
        var currentUserId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");

        if (!ModelState.IsValid)
        {
            await PopulateFormOptionsAsync(model, isAdmin ? null : currentUserId);
            return View(model);
        }

        string ownerId = currentUserId;
        if (isAdmin)
        {
            var chosenPet = await _context.Pets.FindAsync(model.PetId);
            if (chosenPet is null)
            {
                ModelState.AddModelError(nameof(model.PetId), "Seçilen evcil hayvan bulunamadı.");
                await PopulateFormOptionsAsync(model, null);
                return View(model);
            }
            ownerId = chosenPet.OwnerId;
        }

        var appointmentDateTime = model.Date.Date.Add(model.Time);

        var result = await _appointmentService.CreateAppointmentAsync(
            ownerId,
            model.PetId,
            model.ServiceId,
            model.VeterinarianId,
            appointmentDateTime,
            model.OwnerNotes);

        if (result.IsForbidden)
        {
            return Forbid();
        }

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Randevu oluşturulamadı.");
            await PopulateFormOptionsAsync(model, isAdmin ? null : currentUserId);
            return View(model);
        }

        TempData["Success"] = "Randevunuz başarıyla oluşturuldu (Durum: Bekliyor).";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var currentUserId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");

        var appointment = await _context.Appointments.FindAsync(id);
        if (appointment is null)
        {
            return NotFound();
        }

        // IDOR koruması
        if (!isAdmin && appointment.OwnerId != currentUserId)
        {
            return Forbid();
        }

        if (!isAdmin && appointment.Status != AppointmentStatus.Bekliyor)
        {
            TempData["Error"] = "Sadece 'Bekliyor' durumundaki randevular düzenlenebilir.";
            return RedirectToAction(nameof(Index));
        }

        var model = new AppointmentFormViewModel
        {
            Id = appointment.Id,
            PetId = appointment.PetId,
            ServiceId = appointment.ServiceId,
            VeterinarianId = appointment.VeterinarianId,
            Date = appointment.AppointmentDate.Date,
            Time = appointment.AppointmentDate.TimeOfDay,
            OwnerNotes = appointment.OwnerNotes
        };

        await PopulateFormOptionsAsync(model, appointment.OwnerId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AppointmentFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var currentUserId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");

        var existing = await _context.Appointments.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
        if (existing is null)
        {
            return NotFound();
        }

        // IDOR koruması
        if (!isAdmin && existing.OwnerId != currentUserId)
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            await PopulateFormOptionsAsync(model, existing.OwnerId);
            return View(model);
        }

        var appointmentDateTime = model.Date.Date.Add(model.Time);

        var result = await _appointmentService.UpdateAppointmentAsync(
            id,
            currentUserId,
            isAdmin,
            model.PetId,
            model.ServiceId,
            model.VeterinarianId,
            appointmentDateTime,
            model.OwnerNotes);

        if (result.IsForbidden)
        {
            return Forbid();
        }

        if (result.IsNotFound)
        {
            return NotFound();
        }

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Randevu güncellenemedi.");
            await PopulateFormOptionsAsync(model, existing.OwnerId);
            return View(model);
        }

        TempData["Success"] = "Randevu bilgileri başarıyla güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var currentUserId = GetCurrentUserId();
        var result = await _appointmentService.CancelByOwnerAsync(id, currentUserId);

        if (result.IsForbidden)
        {
            return Forbid();
        }

        if (result.IsNotFound)
        {
            return NotFound();
        }

        if (!result.Success)
        {
            TempData["Error"] = result.ErrorMessage ?? "Randevu iptal edilemedi.";
        }
        else
        {
            TempData["Success"] = "Randevunuz iptal edildi.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var currentUserId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");

        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Veterinarian)
            .Include(a => a.Service)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment is null)
        {
            return NotFound();
        }

        // IDOR koruması
        if (!isAdmin && appointment.OwnerId != currentUserId)
        {
            return Forbid();
        }

        return View(appointment);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var currentUserId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");

        var result = await _appointmentService.DeleteAppointmentAsync(id, currentUserId, isAdmin);

        if (result.IsForbidden)
        {
            return Forbid();
        }

        if (result.IsNotFound)
        {
            return NotFound();
        }

        if (!result.Success)
        {
            TempData["Error"] = result.ErrorMessage ?? "Randevu silinemedi.";
        }
        else
        {
            TempData["Success"] = "Randevu kaydı silindi.";
        }

        return RedirectToAction(nameof(Index));
    }

    private string GetCurrentUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    }

    private async Task PopulateFormOptionsAsync(AppointmentFormViewModel model, string? ownerFilterUserId)
    {
        IQueryable<Pet> petsQuery = _context.Pets.Include(p => p.Owner);
        if (!string.IsNullOrWhiteSpace(ownerFilterUserId))
        {
            petsQuery = petsQuery.Where(p => p.OwnerId == ownerFilterUserId);
        }

        var pets = await petsQuery.OrderBy(p => p.Name).ToListAsync();
        model.PetOptions = pets.Select(p => new SelectListItem
        {
            Value = p.Id.ToString(),
            Text = string.IsNullOrWhiteSpace(ownerFilterUserId)
                ? $"{p.Name} ({p.Species}) - {p.Owner?.FullName}"
                : $"{p.Name} ({p.Species} / {p.Breed})",
            Selected = p.Id == model.PetId
        }).ToList();

        var services = await _context.Services
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .ToListAsync();

        model.ServiceOptions = services.Select(s => new SelectListItem
        {
            Value = s.Id.ToString(),
            Text = s.Name,
            Selected = s.Id == model.ServiceId
        }).ToList();

        var vetsQuery = _context.Veterinarians
            .AsNoTracking()
            .Where(v => v.IsActive);

        if (model.ServiceId > 0)
        {
            vetsQuery = vetsQuery.Where(v => v.VeterinarianServices.Any(vs => vs.ServiceId == model.ServiceId));
        }

        var vets = await vetsQuery
            .OrderBy(v => v.FullName)
            .ToListAsync();

        model.VeterinarianOptions = vets.Select(v => new SelectListItem
        {
            Value = v.Id.ToString(),
            Text = $"{v.Title} {v.FullName}".Trim(),
            Selected = v.Id == model.VeterinarianId
        }).ToList();
    }
}
