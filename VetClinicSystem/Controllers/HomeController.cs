using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;
using VetClinicSystem.Models.ViewModels;

namespace VetClinicSystem.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var model = new HomeViewModel
        {
            Clinic = await _context.Clinics.OrderBy(c => c.Id).FirstOrDefaultAsync(),
            ActiveServices = await _context.Services
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .ToListAsync(),
            ActiveVeterinarians = await _context.Veterinarians
                .Include(v => v.VeterinarianServices)
                    .ThenInclude(vs => vs.Service)
                .Include(v => v.Availabilities)
                .Where(v => v.IsActive)
                .OrderBy(v => v.Id)
                .ToListAsync()
        };

        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
