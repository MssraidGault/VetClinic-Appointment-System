using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.DTOs;
using VetClinicSystem.Models.Entities;

namespace VetClinicSystem.Services;

public class AppointmentService
{
    private readonly ApplicationDbContext _context;

    public AppointmentService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceResult<List<AvailableSlotDto>>> GetAvailableSlotsAsync(
        int serviceId,
        DateTime date,
        int? veterinarianId = null)
    {
        var targetDate = date.Date;
        if (targetDate < DateTime.Today)
        {
            return ServiceResult<List<AvailableSlotDto>>.Ok(new List<AvailableSlotDto>());
        }

        var service = await _context.Services
            .FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive);

        if (service is null)
        {
            return ServiceResult<List<AvailableSlotDto>>.NotFound("Seçilen hizmet bulunamadı veya aktif değil.");
        }

        var vetsQuery = _context.Veterinarians
            .Include(v => v.Availabilities)
            .Where(v => v.IsActive && v.VeterinarianServices.Any(vs => vs.ServiceId == serviceId));

        if (veterinarianId.HasValue)
        {
            vetsQuery = vetsQuery.Where(v => v.Id == veterinarianId.Value);
        }

        var vets = await vetsQuery
            .OrderBy(v => v.FullName)
            .ToListAsync();

        if (vets.Count == 0)
        {
            return ServiceResult<List<AvailableSlotDto>>.Ok(new List<AvailableSlotDto>());
        }

        var vetIds = vets.Select(v => v.Id).ToList();
        var dayStart = targetDate;
        var dayEnd = targetDate.AddDays(1);

        var existingAppointments = await _context.Appointments
            .Where(a => vetIds.Contains(a.VeterinarianId)
                        && a.AppointmentDate >= dayStart
                        && a.AppointmentDate < dayEnd
                        && a.Status != AppointmentStatus.Reddedildi
                        && a.Status != AppointmentStatus.IptalEdildi)
            .ToListAsync();

        var slots = new List<AvailableSlotDto>();
        var duration = TimeSpan.FromMinutes(service.DurationMinutes);
        var step = TimeSpan.FromMinutes(30);
        var now = DateTime.Now;

        foreach (var vet in vets)
        {
            var dayAvailabilities = vet.Availabilities
                .Where(a => a.IsActive && a.DayOfWeek == targetDate.DayOfWeek)
                .OrderBy(a => a.StartTime)
                .ToList();

            var vetAppointments = existingAppointments
                .Where(a => a.VeterinarianId == vet.Id)
                .ToList();

            var addedStartTimes = new HashSet<TimeSpan>();

            foreach (var avail in dayAvailabilities)
            {
                var slotStart = avail.StartTime;

                while (slotStart + duration <= avail.EndTime)
                {
                    var slotEnd = slotStart + duration;
                    var slotStartDateTime = targetDate.Add(slotStart);
                    var slotEndDateTime = targetDate.Add(slotEnd);

                    if (targetDate == DateTime.Today && slotStartDateTime <= now)
                    {
                        slotStart = slotStart.Add(step);
                        continue;
                    }

                    bool hasConflict = vetAppointments.Any(a =>
                    {
                        var existingStart = a.AppointmentDate;
                        var existingEnd = a.AppointmentDate.AddMinutes(a.DurationMinutes);
                        return existingStart < slotEndDateTime && slotStartDateTime < existingEnd;
                    });

                    if (!hasConflict && addedStartTimes.Add(slotStart))
                    {
                        slots.Add(new AvailableSlotDto
                        {
                            VeterinarianId = vet.Id,
                            VeterinarianName = $"{vet.Title} {vet.FullName}".Trim(),
                            Specialty = vet.Specialty,
                            ServiceId = service.Id,
                            ServiceName = service.Name,
                            DurationMinutes = service.DurationMinutes,
                            Price = service.Price,
                            Date = targetDate.ToString("yyyy-MM-dd"),
                            StartTime = slotStart.ToString(@"hh\:mm"),
                            EndTime = slotEnd.ToString(@"hh\:mm")
                        });
                    }

                    slotStart = slotStart.Add(step);
                }
            }
        }

        return ServiceResult<List<AvailableSlotDto>>.Ok(slots);
    }

    public async Task<ServiceResult<Appointment>> CreateAppointmentAsync(
        string ownerId,
        int petId,
        int serviceId,
        int veterinarianId,
        DateTime appointmentDate,
        string? ownerNotes)
    {
        var pet = await _context.Pets.FirstOrDefaultAsync(p => p.Id == petId);
        if (pet is null)
        {
            return ServiceResult<Appointment>.NotFound("Evcil hayvan bulunamadı.");
        }

        if (pet.OwnerId != ownerId)
        {
            return ServiceResult<Appointment>.Forbidden("Sadece kendi evcil hayvanınız için randevu oluşturabilirsiniz.");
        }

        var service = await _context.Services
            .FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive);

        if (service is null)
        {
            return ServiceResult<Appointment>.Fail("Seçilen hizmet bulunamadı veya aktif değil.");
        }

        var veterinarian = await _context.Veterinarians
            .Include(v => v.VeterinarianServices)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == veterinarianId && v.IsActive);

        if (veterinarian is null)
        {
            return ServiceResult<Appointment>.Fail("Seçilen veteriner hekim bulunamadı veya aktif değil.");
        }

        if (!veterinarian.VeterinarianServices.Any(vs => vs.ServiceId == serviceId))
        {
            return ServiceResult<Appointment>.Fail("Seçilen veteriner hekim bu hizmeti vermemektedir.");
        }

        if (appointmentDate <= DateTime.Now)
        {
            return ServiceResult<Appointment>.Fail("Geçmiş bir tarih veya saat için randevu oluşturulamaz.");
        }

        var startTime = appointmentDate.TimeOfDay;
        var endTime = startTime.Add(TimeSpan.FromMinutes(service.DurationMinutes));

        bool isWithinAvailability = endTime < TimeSpan.FromDays(1)
            && veterinarian.Availabilities.Any(a =>
                a.IsActive
                && a.DayOfWeek == appointmentDate.DayOfWeek
                && a.StartTime <= startTime
                && endTime <= a.EndTime);

        if (!isWithinAvailability)
        {
            return ServiceResult<Appointment>.Fail("Seçilen hekim bu gün ve saat aralığında müsait değildir.");
        }

        var dayStart = appointmentDate.Date;
        var dayEnd = dayStart.AddDays(1);
        var newStart = appointmentDate;
        var newEnd = appointmentDate.AddMinutes(service.DurationMinutes);

        var dayAppointments = await _context.Appointments
            .Where(a => a.VeterinarianId == veterinarianId
                        && a.AppointmentDate >= dayStart
                        && a.AppointmentDate < dayEnd
                        && a.Status != AppointmentStatus.Reddedildi
                        && a.Status != AppointmentStatus.IptalEdildi)
            .ToListAsync();

        var conflict = dayAppointments.FirstOrDefault(a =>
        {
            var existingStart = a.AppointmentDate;
            var existingEnd = a.AppointmentDate.AddMinutes(a.DurationMinutes);
            return existingStart < newEnd && newStart < existingEnd;
        });

        if (conflict is not null)
        {
            var conflictStart = conflict.AppointmentDate.ToString("HH:mm");
            var conflictEnd = conflict.AppointmentDate.AddMinutes(conflict.DurationMinutes).ToString("HH:mm");
            return ServiceResult<Appointment>.Fail(
                $"Seçilen hekimin {conflictStart} - {conflictEnd} saatleri arasında başka bir randevusu bulunmaktadır.");
        }

        var appointment = new Appointment
        {
            PetId = petId,
            VeterinarianId = veterinarianId,
            ServiceId = serviceId,
            OwnerId = ownerId,
            AppointmentDate = appointmentDate,
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            Status = AppointmentStatus.Bekliyor,
            OwnerNotes = string.IsNullOrWhiteSpace(ownerNotes) ? null : ownerNotes.Trim(),
            CreatedAt = DateTime.Now
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        return ServiceResult<Appointment>.Ok(appointment);
    }

    public async Task<ServiceResult<Appointment>> UpdateStatusAsync(
        int appointmentId,
        AppointmentStatus newStatus,
        string actorUserId,
        bool isAdmin,
        string? examinationNotes = null)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment is null)
        {
            return ServiceResult<Appointment>.NotFound("Randevu bulunamadı.");
        }

        if (!isAdmin && appointment.Veterinarian?.UserId != actorUserId)
        {
            return ServiceResult<Appointment>.Forbidden("Bu randevu üzerinde işlem yapma yetkiniz bulunmamaktadır.");
        }

        appointment.Status = newStatus;

        if (!string.IsNullOrWhiteSpace(examinationNotes))
        {
            appointment.ExaminationNotes = examinationNotes.Trim();
        }

        await _context.SaveChangesAsync();
        return ServiceResult<Appointment>.Ok(appointment);
    }

    public async Task<ServiceResult<Appointment>> UpdateExaminationNotesAsync(
        int appointmentId,
        string examinationNotes,
        string actorUserId,
        bool isAdmin)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment is null)
        {
            return ServiceResult<Appointment>.NotFound("Randevu bulunamadı.");
        }

        if (!isAdmin && appointment.Veterinarian?.UserId != actorUserId)
        {
            return ServiceResult<Appointment>.Forbidden("Sadece kendi randevularınız için muayene notu girebilirsiniz.");
        }

        if (appointment.Status == AppointmentStatus.Reddedildi || appointment.Status == AppointmentStatus.IptalEdildi)
        {
            return ServiceResult<Appointment>.Fail("Reddedilmiş veya iptal edilmiş randevu için muayene notu girilemez.");
        }

        if (string.IsNullOrWhiteSpace(examinationNotes))
        {
            return ServiceResult<Appointment>.Fail("Muayene notu boş bırakılamaz.");
        }

        appointment.ExaminationNotes = examinationNotes.Trim();
        appointment.Status = AppointmentStatus.Tamamlandi;

        await _context.SaveChangesAsync();
        return ServiceResult<Appointment>.Ok(appointment);
    }

    public async Task<ServiceResult<Appointment>> CancelByOwnerAsync(int appointmentId, string ownerId)
    {
        var appointment = await _context.Appointments
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment is null)
        {
            return ServiceResult<Appointment>.NotFound("Randevu bulunamadı.");
        }

        if (appointment.OwnerId != ownerId)
        {
            return ServiceResult<Appointment>.Forbidden("Sadece kendi randevularınızı iptal edebilirsiniz.");
        }

        if (appointment.Status != AppointmentStatus.Bekliyor && appointment.Status != AppointmentStatus.Onaylandi)
        {
            return ServiceResult<Appointment>.Fail("Sadece bekleyen veya onaylanmış randevular iptal edilebilir.");
        }

        appointment.Status = AppointmentStatus.IptalEdildi;
        await _context.SaveChangesAsync();

        return ServiceResult<Appointment>.Ok(appointment);
    }

    public async Task<ServiceResult<Appointment>> UpdateAppointmentAsync(
        int appointmentId,
        string actorUserId,
        bool isAdmin,
        int petId,
        int serviceId,
        int veterinarianId,
        DateTime appointmentDate,
        string? ownerNotes)
    {
        var appointment = await _context.Appointments
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment is null)
        {
            return ServiceResult<Appointment>.NotFound("Randevu bulunamadı.");
        }

        if (!isAdmin)
        {
            if (appointment.OwnerId != actorUserId)
            {
                return ServiceResult<Appointment>.Forbidden("Sadece kendi randevularınızı düzenleyebilirsiniz.");
            }

            if (appointment.Status != AppointmentStatus.Bekliyor)
            {
                return ServiceResult<Appointment>.Fail("Sadece 'Bekliyor' durumundaki randevular düzenlenebilir.");
            }
        }

        var pet = await _context.Pets.FirstOrDefaultAsync(p => p.Id == petId);
        if (pet is null)
        {
            return ServiceResult<Appointment>.NotFound("Evcil hayvan bulunamadı.");
        }

        if (pet.OwnerId != appointment.OwnerId)
        {
            return ServiceResult<Appointment>.Forbidden("Seçilen evcil hayvan randevu sahibine ait değildir.");
        }

        var service = await _context.Services
            .FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive);

        if (service is null)
        {
            return ServiceResult<Appointment>.Fail("Seçilen hizmet bulunamadı veya aktif değil.");
        }

        var veterinarian = await _context.Veterinarians
            .Include(v => v.VeterinarianServices)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == veterinarianId && v.IsActive);

        if (veterinarian is null)
        {
            return ServiceResult<Appointment>.Fail("Seçilen veteriner hekim bulunamadı veya aktif değil.");
        }

        if (!veterinarian.VeterinarianServices.Any(vs => vs.ServiceId == serviceId))
        {
            return ServiceResult<Appointment>.Fail("Seçilen veteriner hekim bu hizmeti vermemektedir.");
        }

        if (appointmentDate <= DateTime.Now)
        {
            return ServiceResult<Appointment>.Fail("Geçmiş bir tarih veya saat için randevu planlanamaz.");
        }

        var startTime = appointmentDate.TimeOfDay;
        var endTime = startTime.Add(TimeSpan.FromMinutes(service.DurationMinutes));

        bool isWithinAvailability = endTime < TimeSpan.FromDays(1)
            && veterinarian.Availabilities.Any(a =>
                a.IsActive
                && a.DayOfWeek == appointmentDate.DayOfWeek
                && a.StartTime <= startTime
                && endTime <= a.EndTime);

        if (!isWithinAvailability)
        {
            return ServiceResult<Appointment>.Fail("Seçilen hekim bu gün ve saat aralığında müsait değildir.");
        }

        var dayStart = appointmentDate.Date;
        var dayEnd = dayStart.AddDays(1);
        var newStart = appointmentDate;
        var newEnd = appointmentDate.AddMinutes(service.DurationMinutes);

        var dayAppointments = await _context.Appointments
            .Where(a => a.Id != appointmentId
                        && a.VeterinarianId == veterinarianId
                        && a.AppointmentDate >= dayStart
                        && a.AppointmentDate < dayEnd
                        && a.Status != AppointmentStatus.Reddedildi
                        && a.Status != AppointmentStatus.IptalEdildi)
            .ToListAsync();

        var conflict = dayAppointments.FirstOrDefault(a =>
        {
            var existingStart = a.AppointmentDate;
            var existingEnd = a.AppointmentDate.AddMinutes(a.DurationMinutes);
            return existingStart < newEnd && newStart < existingEnd;
        });

        if (conflict is not null)
        {
            var conflictStart = conflict.AppointmentDate.ToString("HH:mm");
            var conflictEnd = conflict.AppointmentDate.AddMinutes(conflict.DurationMinutes).ToString("HH:mm");
            return ServiceResult<Appointment>.Fail(
                $"Seçilen hekimin {conflictStart} - {conflictEnd} saatleri arasında başka bir randevusu bulunmaktadır.");
        }

        appointment.PetId = petId;
        appointment.ServiceId = serviceId;
        appointment.VeterinarianId = veterinarianId;
        appointment.AppointmentDate = appointmentDate;
        appointment.DurationMinutes = service.DurationMinutes;
        appointment.Price = service.Price;
        appointment.OwnerNotes = string.IsNullOrWhiteSpace(ownerNotes) ? null : ownerNotes.Trim();

        await _context.SaveChangesAsync();
        return ServiceResult<Appointment>.Ok(appointment);
    }

    public async Task<ServiceResult> DeleteAppointmentAsync(int appointmentId, string actorUserId, bool isAdmin)
    {
        var appointment = await _context.Appointments
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment is null)
        {
            return ServiceResult.NotFound("Randevu bulunamadı.");
        }

        if (!isAdmin)
        {
            if (appointment.OwnerId != actorUserId)
            {
                return ServiceResult.Forbidden("Sadece kendi randevularınızı silebilirsiniz.");
            }

            bool canDelete = appointment.Status == AppointmentStatus.Bekliyor
                             || appointment.Status == AppointmentStatus.IptalEdildi
                             || appointment.Status == AppointmentStatus.Reddedildi;

            if (!canDelete)
            {
                return ServiceResult.Fail(
                    "Onaylanmış veya tamamlanmış randevular doğrudan silinemez. Onaylanmış randevunuzu önce iptal edebilirsiniz.");
            }
        }

        _context.Appointments.Remove(appointment);
        await _context.SaveChangesAsync();

        return ServiceResult.Ok();
    }
}
