using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Entities;

namespace VetClinicSystem.Controllers;

[Authorize(Roles = "Admin")]
public class ServicesController : Controller
{
    private readonly ApplicationDbContext _context;

    public ServicesController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var services = await _context.Services
            .Include(s => s.Clinic)
            .OrderBy(s => s.Name)
            .ToListAsync();

        return View(services);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var clinic = await _context.Clinics.OrderBy(c => c.Id).FirstOrDefaultAsync();
        if (clinic is null)
        {
            TempData["Error"] = "Önce bir klinik tanımlı olmalıdır.";
            return RedirectToAction(nameof(Index));
        }

        return View(new Service
        {
            ClinicId = clinic.Id,
            DurationMinutes = 30,
            IsActive = true
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Service model)
    {
        var clinic = await _context.Clinics.OrderBy(c => c.Id).FirstOrDefaultAsync();
        if (clinic is null)
        {
            TempData["Error"] = "Klinik kaydı bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        model.ClinicId = clinic.Id;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        model.Name = model.Name.Trim();
        model.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();

        _context.Services.Add(model);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"\"{model.Name}\" hizmeti başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var service = await _context.Services.FindAsync(id);
        if (service is null)
        {
            return NotFound();
        }

        return View(service);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Service model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var service = await _context.Services.FindAsync(id);
        if (service is null)
        {
            return NotFound();
        }

        model.ClinicId = service.ClinicId;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        service.Name = model.Name.Trim();
        service.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        service.DurationMinutes = model.DurationMinutes;
        service.Price = model.Price;
        service.IsActive = model.IsActive;

        await _context.SaveChangesAsync();

        TempData["Success"] = $"\"{service.Name}\" hizmeti başarıyla güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var service = await _context.Services
            .Include(s => s.Appointments)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (service is null)
        {
            return NotFound();
        }

        return View(service);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var service = await _context.Services.FindAsync(id);
        if (service is null)
        {
            return NotFound();
        }

        bool hasAppointments = await _context.Appointments.AnyAsync(a => a.ServiceId == id);
        if (hasAppointments)
        {
            TempData["Error"] = $"\"{service.Name}\" hizmetine bağlı randevular bulunduğu için silinemez. Bunun yerine hizmeti pasif duruma alabilirsiniz.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            _context.Services.Remove(service);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"\"{service.Name}\" hizmeti başarıyla silindi.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = $"\"{service.Name}\" hizmeti ilişkili kayıtlar nedeniyle silinemedi.";
        }

        return RedirectToAction(nameof(Index));
    }
}
