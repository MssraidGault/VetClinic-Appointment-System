using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.DTOs;
using VetClinicSystem.Models.Entities;

namespace VetClinicSystem.Controllers.Api;

[ApiController]
[Route("api/reports")]
[Authorize(AuthenticationSchemes = "Identity.Application,McpToken", Roles = "Admin")]
public class ReportsApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public ReportsApiController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet("service-summary")]
    public async Task<ActionResult<ServiceSummaryReportResponseDto>> GetServiceSummary(
        [FromQuery] string? from = null,
        [FromQuery] string? to = null)
    {
        DateTime? fromDate = null;
        DateTime? toDate = null;

        if (!string.IsNullOrWhiteSpace(from))
        {
            if (!DateTime.TryParseExact(from.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedFrom))
            {
                return BadRequest(new { error = "Başlangıç tarihi (from) yyyy-MM-dd formatında olmalıdır." });
            }
            fromDate = parsedFrom.Date;
        }

        if (!string.IsNullOrWhiteSpace(to))
        {
            if (!DateTime.TryParseExact(to.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedTo))
            {
                return BadRequest(new { error = "Bitiş tarihi (to) yyyy-MM-dd formatında olmalıdır." });
            }
            toDate = parsedTo.Date;
        }

        var query = _context.Appointments
            .AsNoTracking()
            .Include(a => a.Service)
            .AsQueryable();

        if (fromDate.HasValue)
        {
            query = query.Where(a => a.AppointmentDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            var exclusiveEnd = toDate.Value.AddDays(1);
            query = query.Where(a => a.AppointmentDate < exclusiveEnd);
        }

        var rows = await query
            .Select(a => new
            {
                a.ServiceId,
                ServiceName = a.Service != null ? a.Service.Name : "Bilinmeyen Hizmet",
                a.Status,
                a.Price
            })
            .ToListAsync();

        var grouped = rows
            .GroupBy(x => new { x.ServiceId, x.ServiceName })
            .Select(g => new ServiceReportDto
            {
                ServiceId = g.Key.ServiceId,
                ServiceName = g.Key.ServiceName,
                TotalAppointments = g.Count(),
                PendingCount = g.Count(x => x.Status == AppointmentStatus.Bekliyor),
                ApprovedCount = g.Count(x => x.Status == AppointmentStatus.Onaylandi),
                CompletedCount = g.Count(x => x.Status == AppointmentStatus.Tamamlandi),
                CancelledOrRejectedCount = g.Count(x => x.Status == AppointmentStatus.IptalEdildi || x.Status == AppointmentStatus.Reddedildi),
                TotalRevenue = g
                    .Where(x => x.Status != AppointmentStatus.IptalEdildi && x.Status != AppointmentStatus.Reddedildi)
                    .Sum(x => x.Price),
                CompletedRevenue = g
                    .Where(x => x.Status == AppointmentStatus.Tamamlandi)
                    .Sum(x => x.Price)
            })
            .OrderByDescending(x => x.TotalAppointments)
            .ThenBy(x => x.ServiceName)
            .ToList();

        var response = new ServiceSummaryReportResponseDto
        {
            From = fromDate?.ToString("yyyy-MM-dd"),
            To = toDate?.ToString("yyyy-MM-dd"),
            GrandTotalAppointments = grouped.Sum(x => x.TotalAppointments),
            GrandTotalRevenue = grouped.Sum(x => x.TotalRevenue),
            GrandCompletedRevenue = grouped.Sum(x => x.CompletedRevenue),
            Services = grouped
        };

        return Ok(response);
    }
}
