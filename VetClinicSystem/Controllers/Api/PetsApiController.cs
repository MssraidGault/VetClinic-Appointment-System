using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.DTOs;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers.Api;

[ApiController]
[Route("api/pets")]
[Authorize(AuthenticationSchemes = "Identity.Application,McpToken")]
public class PetsApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly VaccinationService _vaccinationService;

    public PetsApiController(
        ApplicationDbContext context,
        VaccinationService vaccinationService)
    {
        _context = context;
        _vaccinationService = vaccinationService;
    }

    [HttpGet("{id:int}/vaccinations")]
    public async Task<ActionResult<VaccinationScheduleDto>> GetVaccinations(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdminOrVet = User.IsInRole("Admin") || User.IsInRole("Veteriner");

        if (!isAdminOrVet)
        {
            var petOwnerId = await _context.Pets
                .AsNoTracking()
                .Where(p => p.Id == id)
                .Select(p => p.OwnerId)
                .FirstOrDefaultAsync();

            if (petOwnerId is not null && petOwnerId != userId)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    error = "Başka bir üyeye ait evcil hayvanın aşı kayıtlarına erişim yetkiniz yoktur."
                });
            }
        }

        var result = await _vaccinationService.GetPetVaccinationScheduleAsync(
            userId, isAdminOrVet, petId: id);

        if (result.IsForbidden)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { error = result.ErrorMessage });
        }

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
