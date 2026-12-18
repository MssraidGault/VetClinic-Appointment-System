using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Entities;
using VetClinicSystem.Models.ViewModels;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppointmentService _appointmentService;

    public AdminController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        AppointmentService appointmentService)
    {
        _context = context;
        _userManager = userManager;
        _appointmentService = appointmentService;
    }

    public async Task<IActionResult> Index()
    {
        var members = await _userManager.GetUsersInRoleAsync("Uye");

        var model = new AdminDashboardViewModel
        {
            TotalServices = await _context.Services.CountAsync(),
            TotalVeterinarians = await _context.Veterinarians.CountAsync(),
            TotalMembers = members.Count,
            TotalPets = await _context.Pets.CountAsync(),
            PendingAppointments = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Bekliyor),
            TotalAppointments = await _context.Appointments.CountAsync(),
            RecentAppointments = await _context.Appointments
                .Include(a => a.Pet)
                .Include(a => a.Owner)
                .Include(a => a.Veterinarian)
                .Include(a => a.Service)
                .OrderByDescending(a => a.Status == AppointmentStatus.Bekliyor)
                .ThenByDescending(a => a.AppointmentDate)
                .Take(25)
                .ToListAsync()
        };

        return View(model);
    }

    public IActionResult Reports()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveAppointment(int id)
    {
        return await ChangeAppointmentStatusAsync(id, AppointmentStatus.Onaylandi, "Randevu onaylandı.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectAppointment(int id)
    {
        return await ChangeAppointmentStatusAsync(id, AppointmentStatus.Reddedildi, "Randevu reddedildi.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteAppointment(int id)
    {
        return await ChangeAppointmentStatusAsync(id, AppointmentStatus.Tamamlandi, "Randevu tamamlandı olarak işaretlendi.");
    }

    private async Task<IActionResult> ChangeAppointmentStatusAsync(int id, AppointmentStatus status, string successMessage)
    {
        var actorUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await _appointmentService.UpdateStatusAsync(id, status, actorUserId, isAdmin: true);

        if (!result.Success)
        {
            TempData["Error"] = result.ErrorMessage ?? "İşlem sırasında bir hata oluştu.";
        }
        else
        {
            TempData["Success"] = successMessage;
        }

        return RedirectToAction(nameof(Index));
    }
}
