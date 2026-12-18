using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.DTOs;
using VetClinicSystem.Models.ViewModels;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers.Api;

[ApiController]
[Route("api/veterinarians")]
public class VeterinariansApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly AppointmentService _appointmentService;

    public VeterinariansApiController(
        ApplicationDbContext context,
        AppointmentService appointmentService)
    {
        _context = context;
        _appointmentService = appointmentService;
    }

    [HttpGet]
    public async Task<ActionResult<List<VeterinarianDto>>> GetVeterinarians(
        [FromQuery] string? specialty = null,
        [FromQuery] string? q = null,
        [FromQuery] int? serviceId = null)
    {
        var query = _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.Service)
            .Include(v => v.Availabilities)
            .Where(v => v.IsActive);

        if (serviceId.HasValue)
        {
            query = query.Where(v => v.VeterinarianServices.Any(vs => vs.ServiceId == serviceId.Value));
        }

        var vets = await query
            .OrderBy(v => v.FullName)
            .ToListAsync();

        var searchTerm = !string.IsNullOrWhiteSpace(specialty)
            ? specialty.Trim()
            : q?.Trim();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var trCompare = CultureInfo.GetCultureInfo("tr-TR").CompareInfo;
            vets = vets.Where(v =>
                trCompare.IndexOf(v.Specialty, searchTerm, CompareOptions.IgnoreCase) >= 0
                || trCompare.IndexOf(v.FullName, searchTerm, CompareOptions.IgnoreCase) >= 0
                || trCompare.IndexOf($"{v.Title} {v.FullName}", searchTerm, CompareOptions.IgnoreCase) >= 0
                || v.VeterinarianServices.Any(vs =>
                    vs.Service != null
                    && vs.Service.IsActive
                    && trCompare.IndexOf(vs.Service.Name, searchTerm, CompareOptions.IgnoreCase) >= 0)
            ).ToList();
        }

        var result = vets.Select(v => new VeterinarianDto
        {
            Id = v.Id,
            FullName = v.FullName,
            Title = v.Title,
            Specialty = v.Specialty,
            Bio = v.Bio,
            Phone = v.Phone,
            Services = v.VeterinarianServices
                .Where(vs => vs.Service != null && vs.Service.IsActive)
                .OrderBy(vs => vs.Service!.Name)
                .Select(vs => new VeterinarianServiceSummaryDto
                {
                    ServiceId = vs.ServiceId,
                    Name = vs.Service!.Name,
                    DurationMinutes = vs.Service.DurationMinutes,
                    Price = vs.Service.Price
                })
                .ToList(),
            Availabilities = v.Availabilities
                .Where(a => a.IsActive)
                .OrderBy(a => a.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)a.DayOfWeek)
                .ThenBy(a => a.StartTime)
                .Select(a => new VeterinarianAvailabilitySummaryDto
                {
                    DayOfWeek = a.DayOfWeek,
                    DayName = TurkishDateHelper.GetDayName(a.DayOfWeek),
                    StartTime = a.StartTime.ToString(@"hh\:mm"),
                    EndTime = a.EndTime.ToString(@"hh\:mm")
                })
                .ToList()
        }).ToList();

        return Ok(result);
    }

    [HttpGet("available")]
    public async Task<ActionResult<List<AvailableSlotDto>>> GetAvailable(
        [FromQuery] int serviceId,
        [FromQuery] string? date,
        [FromQuery] int? veterinarianId = null)
    {
        if (serviceId <= 0)
        {
            return BadRequest(new { error = "Geçerli bir serviceId parametresi gereklidir." });
        }

        if (string.IsNullOrWhiteSpace(date)
            || !DateTime.TryParseExact(date.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
        {
            return BadRequest(new { error = "Tarih parametresi yyyy-MM-dd formatında olmalıdır (örn: 2026-12-21)." });
        }

        var result = await _appointmentService.GetAvailableSlotsAsync(serviceId, parsedDate, veterinarianId);

        if (result.IsNotFound)
        {
            return NotFound(new { error = result.ErrorMessage });
        }

        if (!result.Success)
        {
            return BadRequest(new { error = result.ErrorMessage });
        }

        return Ok(result.Data);
    }
}
