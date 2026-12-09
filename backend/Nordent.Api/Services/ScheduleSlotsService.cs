using Microsoft.EntityFrameworkCore;
using Nordent.Api.Contracts.Slots;
using Nordent.Api.Data;
using Nordent.Api.Entities;

namespace Nordent.Api.Services;

public sealed class ScheduleSlotsService(AppDbContext db)
{
    public const string ClinicTimeZone = "Asia/Novosibirsk";
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById(ClinicTimeZone);

    public async Task<SlotsResponse> GetAsync(Guid doctorId, Guid serviceId, DateOnly date, CancellationToken cancellationToken)
    {
        var eligible = await (from link in db.Set<DoctorService>()
                              join doctor in db.Set<Doctor>() on link.DoctorId equals doctor.Id
                              join service in db.Set<Service>() on link.ServiceId equals service.Id
                              where doctor.Id == doctorId && doctor.IsActive && service.Id == serviceId && service.IsActive
                              select new { service.DurationMinutes }).SingleOrDefaultAsync(cancellationToken);
        var slots = new List<ScheduleSlotResponse>();
        if (eligible is not null)
        {
            var intervals = await db.Set<DoctorWorkInterval>()
                .Where(interval => interval.DoctorId == doctorId && interval.Date == date)
                .OrderBy(interval => interval.StartTime)
                .ThenBy(interval => interval.Id)
                .Select(interval => new { interval.StartTime, interval.EndTime })
                .ToListAsync(cancellationToken);
            // Повреждённое расписание не должно выдавать дубли или вводить в заблуждение.
            for (var index = 1; index < intervals.Count; index++)
            {
                if (intervals[index].StartTime < intervals[index - 1].EndTime)
                    throw new InvalidOperationException("Overlapping work intervals detected.");
            }
            // Интервал суток задаётся местным временем клиники, записи хранятся в UTC.
            var localDayStart = date.ToDateTime(TimeOnly.MinValue);
            var localDayEnd = date.AddDays(1).ToDateTime(TimeOnly.MinValue);
            if (Zone.IsInvalidTime(localDayStart) || Zone.IsAmbiguousTime(localDayStart) ||
                Zone.IsInvalidTime(localDayEnd) || Zone.IsAmbiguousTime(localDayEnd))
                throw new InvalidOperationException("Ambiguous or invalid schedule day boundary.");

            var dayStart = new DateTimeOffset(localDayStart, Zone.GetUtcOffset(localDayStart)).ToUniversalTime();
            var dayEnd = new DateTimeOffset(localDayEnd, Zone.GetUtcOffset(localDayEnd)).ToUniversalTime();
            var busy = await db.Set<Booking>()
                .Where(booking => booking.DoctorId == doctorId &&
                    booking.Status == BookingStatus.Confirmed &&
                    booking.StartAtUtc < dayEnd && booking.EndAtUtc > dayStart)
                .Select(booking => new { booking.StartAtUtc, booking.EndAtUtc })
                .ToListAsync(cancellationToken);

            foreach (var interval in intervals)
            {
                var minutes = (int)Math.Ceiling(interval.StartTime.ToTimeSpan().TotalMinutes / 15) * 15;
                var endMinutes = interval.EndTime.ToTimeSpan().TotalMinutes;
                while (minutes + eligible.DurationMinutes <= endMinutes)
                {
                    var start = date.ToDateTime(TimeOnly.MinValue).AddMinutes(minutes);
                    var end = start.AddMinutes(eligible.DurationMinutes);
                    // Не угадываем смещение на исторических переходах времени.
                    if (!Zone.IsInvalidTime(start) && !Zone.IsInvalidTime(end) &&
                        !Zone.IsAmbiguousTime(start) && !Zone.IsAmbiguousTime(end))
                    {
                        var startAt = new DateTimeOffset(start, Zone.GetUtcOffset(start));
                        var endAt = new DateTimeOffset(end, Zone.GetUtcOffset(end));
                        // Полуоткрытые интервалы: приём, заканчивающийся в начале окна,
                        // не пересекается с ним.
                        if (!busy.Any(booking => booking.StartAtUtc < endAt && booking.EndAtUtc > startAt))
                            slots.Add(new ScheduleSlotResponse(startAt, endAt));
                    }
                    minutes += 15;
                }
            }
        }
        return new SlotsResponse(ClinicTimeZone, "scheduleAndBookings",
            "Окна рассчитаны по расписанию и текущим записям; удержания не проверяются, доступность может измениться.", slots);
    }
}
