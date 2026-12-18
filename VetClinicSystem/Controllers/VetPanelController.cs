using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Entities;
using VetClinicSystem.Models.ViewModels;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

[Authorize(Roles = "Veteriner")]
public class VetPanelController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly AppointmentService _appointmentService;
    private readonly VaccinationService _vaccinationService;

    public VetPanelController(
        ApplicationDbContext context,
        AppointmentService appointmentService,
        VaccinationService vaccinationService)
    {
        _context = context;
        _appointmentService = appointmentService;
        _vaccinationService = vaccinationService;
    }

    public async Task<IActionResult> Index(AppointmentStatus? status = null)
    {
        var vet = await GetCurrentVeterinarianAsync();
        if (vet is null)
        {
            TempData["Error"] = "Hesabınıza bağlı bir veteriner profili bulunamadı.";
            return RedirectToAction("Index", "Home");
        }

        IQueryable<Appointment> query = _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Owner)
            .Include(a => a.Service)
            .Where(a => a.VeterinarianId == vet.Id);

        if (status.HasValue)
        {
            query = query.Where(a => a.Status == status.Value);
        }

        var appointments = await query
            .OrderByDescending(a => a.Status == AppointmentStatus.Bekliyor)
            .ThenByDescending(a => a.AppointmentDate)
            .ToListAsync();

        var model = new VetPanelDashboardViewModel
        {
            Veterinarian = vet,
            SelectedStatus = status,
            Appointments = appointments
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var userId = GetCurrentUserId();
        var result = await _appointmentService.UpdateStatusAsync(
            id, AppointmentStatus.Onaylandi, userId, isAdmin: false);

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
            TempData["Error"] = result.ErrorMessage ?? "Randevu onaylanamadı.";
        }
        else
        {
            TempData["Success"] = "Randevu onaylandı.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id)
    {
        var userId = GetCurrentUserId();
        var result = await _appointmentService.UpdateStatusAsync(
            id, AppointmentStatus.Reddedildi, userId, isAdmin: false);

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
            TempData["Error"] = result.ErrorMessage ?? "Randevu reddedilemedi.";
        }
        else
        {
            TempData["Success"] = "Randevu reddedildi.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Examination(int id)
    {
        var userId = GetCurrentUserId();
        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Owner)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment is null)
        {
            return NotFound();
        }

        // IDOR koruması: yalnızca kendi randevusuna erişebilir
        if (appointment.Veterinarian?.UserId != userId)
        {
            return Forbid();
        }

        var model = new ExaminationNoteViewModel
        {
            AppointmentId = appointment.Id,
            PetName = appointment.Pet?.Name ?? "-",
            PetSpecies = appointment.Pet?.Species ?? "-",
            OwnerName = appointment.Owner?.FullName ?? "-",
            ServiceName = appointment.Service?.Name ?? "-",
            AppointmentDate = appointment.AppointmentDate,
            CurrentStatus = appointment.Status,
            OwnerNotes = appointment.OwnerNotes,
            ExaminationNotes = appointment.ExaminationNotes ?? string.Empty
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Examination(ExaminationNoteViewModel model)
    {
        var userId = GetCurrentUserId();

        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Owner)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == model.AppointmentId);

        if (appointment is null)
        {
            return NotFound();
        }

        if (appointment.Veterinarian?.UserId != userId)
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            model.PetName = appointment.Pet?.Name ?? "-";
            model.PetSpecies = appointment.Pet?.Species ?? "-";
            model.OwnerName = appointment.Owner?.FullName ?? "-";
            model.ServiceName = appointment.Service?.Name ?? "-";
            model.AppointmentDate = appointment.AppointmentDate;
            model.CurrentStatus = appointment.Status;
            model.OwnerNotes = appointment.OwnerNotes;
            return View(model);
        }

        var result = await _appointmentService.UpdateExaminationNotesAsync(
            model.AppointmentId, model.ExaminationNotes, userId, isAdmin: false);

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
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Muayene notu kaydedilemedi.");
            model.PetName = appointment.Pet?.Name ?? "-";
            model.PetSpecies = appointment.Pet?.Species ?? "-";
            model.OwnerName = appointment.Owner?.FullName ?? "-";
            model.ServiceName = appointment.Service?.Name ?? "-";
            model.AppointmentDate = appointment.AppointmentDate;
            model.CurrentStatus = appointment.Status;
            model.OwnerNotes = appointment.OwnerNotes;
            return View(model);
        }

        TempData["Success"] = "Muayene notu kaydedildi ve randevu tamamlandı olarak işaretlendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> AddVaccination(int petId)
    {
        var vet = await GetCurrentVeterinarianAsync();
        if (vet is null)
        {
            return Forbid();
        }

        var pet = await _context.Pets
            .Include(p => p.Owner)
            .FirstOrDefaultAsync(p => p.Id == petId);

        if (pet is null)
        {
            return NotFound();
        }

        // IDOR koruması: yalnızca kendi hastasına aşı ekleyebilir
        if (!await IsOwnPatientAsync(vet.Id, petId))
        {
            return Forbid();
        }

        var scheduleResult = await _vaccinationService.GetPetVaccinationScheduleAsync(
            ownerId: null, isAdminOrVet: true, petId: petId);

        var model = new AddVaccinationViewModel
        {
            PetId = pet.Id,
            PetName = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            OwnerName = pet.Owner?.FullName ?? "-",
            DateAdministered = DateTime.Today,
            ExistingSchedule = scheduleResult.Data
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddVaccination(AddVaccinationViewModel model)
    {
        var vet = await GetCurrentVeterinarianAsync();
        if (vet is null)
        {
            return Forbid();
        }

        var pet = await _context.Pets
            .Include(p => p.Owner)
            .FirstOrDefaultAsync(p => p.Id == model.PetId);

        if (pet is null)
        {
            return NotFound();
        }

        if (!await IsOwnPatientAsync(vet.Id, model.PetId))
        {
            return Forbid();
        }

        if (model.NextDueDate.HasValue && model.NextDueDate.Value.Date < model.DateAdministered.Date)
        {
            ModelState.AddModelError(nameof(model.NextDueDate), "Sonraki doz tarihi uygulama tarihinden önce olamaz.");
        }

        if (!ModelState.IsValid)
        {
            var scheduleResult = await _vaccinationService.GetPetVaccinationScheduleAsync(
                ownerId: null, isAdminOrVet: true, petId: model.PetId);
            model.PetName = pet.Name;
            model.Species = pet.Species;
            model.Breed = pet.Breed;
            model.OwnerName = pet.Owner?.FullName ?? "-";
            model.ExistingSchedule = scheduleResult.Data;
            return View(model);
        }

        var record = new VaccinationRecord
        {
            PetId = pet.Id,
            VaccineName = model.VaccineName.Trim(),
            DateAdministered = model.DateAdministered.Date,
            NextDueDate = model.NextDueDate?.Date,
            Notes = string.IsNullOrWhiteSpace(model.Notes) ? null : model.Notes.Trim(),
            VeterinarianId = vet.Id
        };

        _context.VaccinationRecords.Add(record);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"{pet.Name} için \"{record.VaccineName}\" aşı kaydı eklendi.";
        return RedirectToAction(nameof(AddVaccination), new { petId = pet.Id });
    }

    private string GetCurrentUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    }

    private async Task<Veterinarian?> GetCurrentVeterinarianAsync()
    {
        var userId = GetCurrentUserId();
        return await _context.Veterinarians.FirstOrDefaultAsync(v => v.UserId == userId);
    }

    private async Task<bool> IsOwnPatientAsync(int veterinarianId, int petId)
    {
        return await _context.Appointments.AnyAsync(a => a.VeterinarianId == veterinarianId && a.PetId == petId)
               || await _context.VaccinationRecords.AnyAsync(vr => vr.VeterinarianId == veterinarianId && vr.PetId == petId);
    }
}
