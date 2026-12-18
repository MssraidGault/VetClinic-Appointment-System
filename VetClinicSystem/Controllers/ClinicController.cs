using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Entities;

namespace VetClinicSystem.Controllers;

[Authorize(Roles = "Admin")]
public class ClinicController : Controller
{
    private readonly ApplicationDbContext _context;

    public ClinicController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var clinic = await _context.Clinics
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync();

        if (clinic is null)
        {
            TempData["Error"] = "Klinik kaydı bulunamadı.";
            return RedirectToAction("Index", "Admin");
        }

        return View(clinic);
    }

    [HttpGet]
    public async Task<IActionResult> Edit()
    {
        var clinic = await _context.Clinics
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync();

        if (clinic is null)
        {
            return NotFound();
        }

        return View(clinic);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Clinic model)
    {
        if (model.ClosingTime <= model.OpeningTime)
        {
            ModelState.AddModelError(nameof(model.ClosingTime), "Kapanış saati açılış saatinden sonra olmalıdır.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var clinic = await _context.Clinics.FirstOrDefaultAsync(c => c.Id == model.Id);
        if (clinic is null)
        {
            return NotFound();
        }

        clinic.Name = model.Name.Trim();
        clinic.Address = model.Address.Trim();
        clinic.Phone = model.Phone.Trim();
        clinic.Email = model.Email.Trim();
        clinic.OpeningTime = model.OpeningTime;
        clinic.ClosingTime = model.ClosingTime;
        clinic.WorkingDays = model.WorkingDays.Trim();
        clinic.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();

        await _context.SaveChangesAsync();

        TempData["Success"] = "Klinik bilgileri başarıyla güncellendi.";
        return RedirectToAction(nameof(Index));
    }
}
