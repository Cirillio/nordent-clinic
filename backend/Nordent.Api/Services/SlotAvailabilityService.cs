using Microsoft.EntityFrameworkCore;
using Nordent.Api.Contracts.Slots;
using Nordent.Api.Data;

namespace Nordent.Api.Services;

public enum SlotLookupStatus
{
    Ok,
    ServiceNotFound,
    DoctorNotFound
}

public sealed record SlotLookupResult(SlotLookupStatus Status, AvailableSlotsResponse? Data);

// Рассчитывает доступные 15-минутные начала приёма по недельному графику и исключениям.
public sealed class SlotAvailabilityService(AppDbContext db)
{
    public const string ClinicTimeZoneId = "Asia/Novosibirsk";
    private const int SlotStepMinutes = 15;

    private static readonly TimeZoneInfo ClinicTimeZone = ResolveClinicTimeZone();

    // Возвращает свободные окна для выбранной услуги, местной даты и опционального врача (без броней и Redis hold).
    public async Task<SlotLookupResult> GetAvailableSlotsAsync(
        Guid serviceId,
        DateOnly localDate,
        Guid? doctorId,
        CancellationToken cancellationToken)
    {
        var activeService = await db.Services
            .AsNoTracking()
            .AnyAsync(service => service.Id == serviceId && service.IsActive, cancellationToken);

        if (!activeService)
        {
            return new SlotLookupResult(SlotLookupStatus.ServiceNotFound, null);
        }

        var candidatesQuery = db.DoctorServices
            .AsNoTracking()
            .Where(link => link.ServiceId == serviceId && link.Doctor.IsActive);

        if (doctorId.HasValue)
        {
            candidatesQuery = candidatesQuery.Where(link => link.DoctorId == doctorId.Value);
        }

        var candidates = await candidatesQuery
            .Select(link => new
            {
                link.DoctorId,
                link.Doctor.FullName,
                link.DurationMinutes
            })
            .ToListAsync(cancellationToken);

        if (doctorId.HasValue && candidates.Count == 0)
        {
            return new SlotLookupResult(SlotLookupStatus.DoctorNotFound, null);
        }

        if (candidates.Count == 0)
        {
            return new SlotLookupResult(
                SlotLookupStatus.Ok,
                new AvailableSlotsResponse(serviceId, localDate, ClinicTimeZoneId, []));
        }

        var doctorIds = candidates.Select(c => c.DoctorId).ToList();
        var isoDayOfWeek = ToIsoDayOfWeek(localDate);

        // Загружаем исключения на дату: при наличии исключение полностью заменяет обычный день.
        var exceptions = await db.DoctorScheduleExceptions
            .AsNoTracking()
            .Where(e => doctorIds.Contains(e.DoctorId) && e.LocalDate == localDate)
            .Select(e => new
            {
                e.DoctorId,
                Intervals = e.Intervals
                    .Where(i => i.Room.IsActive)
                    .OrderBy(i => i.StartLocalTime)
                    .Select(i => new EffectiveInterval(i.StartLocalTime, i.EndLocalTime, i.RoomId, i.Room.Name))
                    .ToList()
            })
            .ToDictionaryAsync(e => e.DoctorId, e => e.Intervals, cancellationToken);

        var doctorsWithoutException = doctorIds.Where(id => !exceptions.ContainsKey(id)).ToList();

        var weeklyByDoctor = new Dictionary<Guid, List<EffectiveInterval>>();
        if (doctorsWithoutException.Count > 0)
        {
            var weeklyRows = await db.DoctorWeeklySchedules
                .AsNoTracking()
                .Where(w =>
                    doctorsWithoutException.Contains(w.ScheduleVersion.DoctorId) &&
                    w.ScheduleVersion.ValidFrom <= localDate &&
                    (w.ScheduleVersion.ValidTo == null || w.ScheduleVersion.ValidTo > localDate) &&
                    w.DayOfWeek == isoDayOfWeek &&
                    w.Room.IsActive)
                .OrderBy(w => w.StartLocalTime)
                .Select(w => new
                {
                    w.ScheduleVersion.DoctorId,
                    w.StartLocalTime,
                    w.EndLocalTime,
                    w.RoomId,
                    RoomName = w.Room.Name
                })
                .ToListAsync(cancellationToken);

            foreach (var row in weeklyRows)
            {
                if (!weeklyByDoctor.TryGetValue(row.DoctorId, out var list))
                {
                    list = [];
                    weeklyByDoctor[row.DoctorId] = list;
                }

                list.Add(new EffectiveInterval(row.StartLocalTime, row.EndLocalTime, row.RoomId, row.RoomName));
            }
        }

        var slots = new List<SlotItemResponse>();

        foreach (var candidate in candidates)
        {
            List<EffectiveInterval> dayIntervals;
            if (exceptions.TryGetValue(candidate.DoctorId, out var exceptionIntervals))
            {
                dayIntervals = exceptionIntervals;
            }
            else if (weeklyByDoctor.TryGetValue(candidate.DoctorId, out var weeklyIntervals))
            {
                dayIntervals = weeklyIntervals;
            }
            else
            {
                continue;
            }

            foreach (var interval in dayIntervals)
            {
                foreach (var (startLocal, endLocal) in GenerateStartsForInterval(
                             interval.StartLocalTime,
                             interval.EndLocalTime,
                             candidate.DurationMinutes))
                {
                    var startUtc = ToUtcOffset(localDate, startLocal);
                    var endUtc = ToUtcOffset(localDate, endLocal);

                    slots.Add(new SlotItemResponse(
                        candidate.DoctorId,
                        candidate.FullName,
                        interval.RoomId,
                        interval.RoomName,
                        startLocal,
                        endLocal,
                        startUtc,
                        endUtc,
                        candidate.DurationMinutes));
                }
            }
        }

        slots.Sort((a, b) =>
        {
            var timeCmp = a.StartLocalTime.CompareTo(b.StartLocalTime);
            if (timeCmp != 0) return timeCmp;
            var nameCmp = string.Compare(a.DoctorFullName, b.DoctorFullName, StringComparison.Ordinal);
            return nameCmp != 0 ? nameCmp : a.DoctorId.CompareTo(b.DoctorId);
        });

        return new SlotLookupResult(
            SlotLookupStatus.Ok,
            new AvailableSlotsResponse(serviceId, localDate, ClinicTimeZoneId, slots));
    }

    // Вычисляет начала приёма с шагом 15 минут с полным вхождением в непрерывный интервал.
    public static List<(TimeOnly Start, TimeOnly End)> GenerateStartsForInterval(
        TimeOnly intervalStart,
        TimeOnly intervalEnd,
        int durationMinutes)
    {
        var result = new List<(TimeOnly Start, TimeOnly End)>();
        if (durationMinutes <= 0 || intervalEnd <= intervalStart)
        {
            return result;
        }

        var startSpan = intervalStart.ToTimeSpan();
        var endSpan = intervalEnd.ToTimeSpan();
        var duration = TimeSpan.FromMinutes(durationMinutes);
        var step = TimeSpan.FromMinutes(SlotStepMinutes);

        for (var cursor = startSpan; cursor + duration <= endSpan; cursor += step)
        {
            result.Add((TimeOnly.FromTimeSpan(cursor), TimeOnly.FromTimeSpan(cursor + duration)));
        }

        return result;
    }

    public static byte ToIsoDayOfWeek(DateOnly date) =>
        date.DayOfWeek == DayOfWeek.Sunday ? (byte)7 : (byte)date.DayOfWeek;

    public static DateTimeOffset ToUtcOffset(DateOnly localDate, TimeOnly localTime)
    {
        var unspecified = localDate.ToDateTime(localTime, DateTimeKind.Unspecified);
        var utc = TimeZoneInfo.ConvertTimeToUtc(unspecified, ClinicTimeZone);
        return new DateTimeOffset(utc, TimeSpan.Zero);
    }

    private static TimeZoneInfo ResolveClinicTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(ClinicTimeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("N. Central Asia Standard Time");
        }
    }

    private sealed record EffectiveInterval(TimeOnly StartLocalTime, TimeOnly EndLocalTime, Guid RoomId, string RoomName);
}
