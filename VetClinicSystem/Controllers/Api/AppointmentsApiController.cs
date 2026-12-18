using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.DTOs;
using VetClinicSystem.Models.ViewModels;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers.Api;

[ApiController]
[Route("api/appointments")]
[Authorize(AuthenticationSchemes = "Identity.Application,McpToken")]
public class AppointmentsApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly AppointmentService _appointmentService;

    public AppointmentsApiController(
        ApplicationDbContext context,
        AppointmentService appointmentService)
    {
        _context = context;
        _appointmentService = appointmentService;
    }

    [HttpPost]
    public async Task<ActionResult<AppointmentResponseDto>> Create([FromBody] CreateAppointmentApiDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        var result = await _appointmentService.CreateAppointmentAsync(
            ownerId,
            dto.PetId,
            dto.ServiceId,
            dto.VeterinarianId,
            dto.AppointmentDate,
            dto.OwnerNotes);

        if (result.IsForbidden)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { error = result.ErrorMessage });
        }

        if (result.IsNotFound)
        {
            return NotFound(new { error = result.ErrorMessage });
        }

        if (!result.Success || result.Data is null)
        {
            return BadRequest(new { error = result.ErrorMessage });
        }

        var created = await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
            .FirstAsync(a => a.Id == result.Data.Id);

        var response = new AppointmentResponseDto
        {
            Id = created.Id,
            PetId = created.PetId,
            PetName = created.Pet?.Name ?? string.Empty,
            ServiceId = created.ServiceId,
            ServiceName = created.Service?.Name ?? string.Empty,
            VeterinarianId = created.VeterinarianId,
            VeterinarianName = created.Veterinarian is null
                ? string.Empty
                : $"{created.Veterinarian.Title} {created.Veterinarian.FullName}".Trim(),
            AppointmentDate = created.AppointmentDate,
            DurationMinutes = created.DurationMinutes,
            Price = created.Price,
            Status = TurkishDateHelper.GetStatusText(created.Status),
            OwnerNotes = created.OwnerNotes,
            CreatedAt = created.CreatedAt
        };

        return StatusCode(StatusCodes.Status201Created, response);
    }
}
