using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Nordent.Api.Contracts.Schedules;
using Nordent.Api.Data;
using Nordent.Api.Entities;

namespace Nordent.Api.Services;

public enum ScheduleOperationStatus
{
    Ok,
    NotFound,
    ValidationError,
    Conflict
}

public sealed record ScheduleOperationResult<T>(
    ScheduleOperationStatus Status,
    T? Data,
    string? ErrorMessage = null);

// Управляет версиями недельного графика, исключениями по датам и переносом кабинета на дату.
public sealed class ScheduleManagementService(AppDbContext db, IDataProtectionProvider protectionProvider)
{
    private static readonly TimeSpan PreviewLifetime = TimeSpan.FromMinutes(5);
    private readonly ITimeLimitedDataProtector transferProtector = protectionProvider
        .CreateProtector("ScheduleRoomTransfer.v2").ToTimeLimitedDataProtector();

    // Возвращает все версии недельного графика врача в хронологическом порядке.
    public async Task<ScheduleOperationResult<List<ScheduleVersionResponse>>> GetVersionsAsync(
        Guid doctorId,
        CancellationToken cancellationToken)
    {
        var doctorExists = await db.Doctors
            .AsNoTracking()
            .AnyAsync(d => d.Id == doctorId, cancellationToken);

        if (!doctorExists)
        {
            return new(ScheduleOperationStatus.NotFound, null, "Врач не найден.");
        }

        var versions = await db.DoctorScheduleVersions
            .AsNoTracking()
            .Where(v => v.DoctorId == doctorId)
            .OrderBy(v => v.ValidFrom)
            .Select(v => new ScheduleVersionResponse(
                v.Id,
                v.DoctorId,
                v.ValidFrom,
                v.ValidTo,
                v.WeeklySchedules
                    .OrderBy(w => w.DayOfWeek)
                    .ThenBy(w => w.StartLocalTime)
                    .Select(w => new ScheduleVersionIntervalResponse(
                        w.Id,
                        w.DayOfWeek,
                        w.StartLocalTime,
                        w.EndLocalTime,
                        w.RoomId,
                        w.Room.Name))
                    .ToList()))
            .ToListAsync(cancellationToken);

        return new(ScheduleOperationStatus.Ok, versions);
    }

    // Создаёт версию недельного графика с проверкой непересечения периодов, смен врача и кабинетов.
    public async Task<ScheduleOperationResult<ScheduleVersionResponse>> CreateVersionAsync(
        Guid doctorId,
        CreateScheduleVersionRequest request,
        CancellationToken cancellationToken)
    {
        if (request.ValidTo.HasValue && request.ValidTo.Value <= request.ValidFrom)
        {
            return new(ScheduleOperationStatus.ValidationError, null, "Дата окончания периода должна быть строго позже даты начала.");
        }

        var intervals = request.Intervals ?? [];
        foreach (var item in intervals)
        {
            if (item.DayOfWeek < 1 || item.DayOfWeek > 7)
            {
                return new(ScheduleOperationStatus.ValidationError, null, "День недели должен быть в диапазоне от 1 (пн) до 7 (вс).");
            }

            if (item.EndLocalTime <= item.StartLocalTime)
            {
                return new(ScheduleOperationStatus.ValidationError, null, "Время окончания интервала должно быть позже времени начала.");
            }
        }

        // Проверяем пересечения внутри самого запроса по дням недели.
        foreach (var dayGroup in intervals.GroupBy(i => i.DayOfWeek))
        {
            var ordered = dayGroup.OrderBy(i => i.StartLocalTime).ToList();
            for (var i = 1; i < ordered.Count; i++)
            {
                if (IntervalsOverlap(ordered[i - 1].StartLocalTime, ordered[i - 1].EndLocalTime, ordered[i].StartLocalTime, ordered[i].EndLocalTime))
                {
                    return new(ScheduleOperationStatus.Conflict, null, $"Пересекающиеся рабочие интервалы врача в день недели {dayGroup.Key}.");
                }
            }
        }

        await using var transaction = await BeginSerializableIfSupportedAsync(cancellationToken);

        var doctor = await db.Doctors.FirstOrDefaultAsync(d => d.Id == doctorId && d.IsActive, cancellationToken);
        if (doctor is null)
        {
            return new(ScheduleOperationStatus.NotFound, null, "Активный врач не найден.");
        }

        var roomIds = intervals.Select(i => i.RoomId).Distinct().ToList();
        var activeRooms = await db.Rooms
            .Where(r => roomIds.Contains(r.Id) && r.IsActive)
            .ToDictionaryAsync(r => r.Id, cancellationToken);

        if (activeRooms.Count != roomIds.Count)
        {
            return new(ScheduleOperationStatus.ValidationError, null, "Один или несколько указанных кабинетов не найдены или неактивны.");
        }

        // Проверяем пересечение периодов версий этого же врача.
        var existingDoctorVersions = await db.DoctorScheduleVersions
            .AsNoTracking()
            .Where(v => v.DoctorId == doctorId)
            .Select(v => new { v.ValidFrom, v.ValidTo })
            .ToListAsync(cancellationToken);

        if (existingDoctorVersions.Any(v => PeriodsOverlap(v.ValidFrom, v.ValidTo, request.ValidFrom, request.ValidTo)))
        {
            return new(ScheduleOperationStatus.Conflict, null, "Период новой версии пересекается с существующей версией графика врача.");
        }

        // Проверяем пересечение кабинетов с версиями других врачей в пересекающемся периоде.
        if (intervals.Count > 0)
        {
            var otherWeekly = await db.DoctorWeeklySchedules
                .AsNoTracking()
                .Where(w =>
                    w.ScheduleVersion.DoctorId != doctorId &&
                    roomIds.Contains(w.RoomId))
                .Select(w => new
                {
                    w.ScheduleVersion.ValidFrom,
                    w.ScheduleVersion.ValidTo,
                    w.DayOfWeek,
                    w.StartLocalTime,
                    w.EndLocalTime,
                    w.RoomId,
                    RoomName = w.Room.Name
                })
                .ToListAsync(cancellationToken);

            var otherExceptions = await db.DoctorScheduleExceptionIntervals
                .AsNoTracking()
                .Where(interval => interval.Exception.DoctorId != doctorId
                    && roomIds.Contains(interval.RoomId)
                    && request.ValidFrom <= interval.Exception.LocalDate
                    && (request.ValidTo == null || interval.Exception.LocalDate < request.ValidTo)
                    && !db.DoctorScheduleExceptions.Any(exception => exception.DoctorId == doctorId
                        && exception.LocalDate == interval.Exception.LocalDate))
                .Select(interval => new
                {
                    interval.Exception.LocalDate, interval.RoomId,
                    interval.StartLocalTime, interval.EndLocalTime
                })
                .ToListAsync(cancellationToken);

            foreach (var item in intervals)
            {
                if (otherExceptions.Any(other => other.RoomId == item.RoomId
                    && SlotAvailabilityService.ToIsoDayOfWeek(other.LocalDate) == item.DayOfWeek
                    && IntervalsOverlap(other.StartLocalTime, other.EndLocalTime, item.StartLocalTime, item.EndLocalTime)))
                {
                    return new(ScheduleOperationStatus.Conflict, null, "Кабинет уже занят разовой сменой другого врача.");
                }

                var clash = otherWeekly.FirstOrDefault(other =>
                    other.RoomId == item.RoomId &&
                    other.DayOfWeek == item.DayOfWeek &&
                    PeriodsOverlap(other.ValidFrom, other.ValidTo, request.ValidFrom, request.ValidTo) &&
                    IntervalsOverlap(other.StartLocalTime, other.EndLocalTime, item.StartLocalTime, item.EndLocalTime));

                if (clash is not null)
                {
                    return new(
                        ScheduleOperationStatus.Conflict,
                        null,
                        $"Кабинет «{clash.RoomName}» уже занят другим врачом в день недели {item.DayOfWeek} ({clash.StartLocalTime:HH\\:mm}–{clash.EndLocalTime:HH\\:mm}).");
                }
            }
        }

        var version = new DoctorScheduleVersion
        {
            Id = Guid.NewGuid(),
            DoctorId = doctorId,
            ValidFrom = request.ValidFrom,
            ValidTo = request.ValidTo,
            Doctor = doctor
        };

        foreach (var item in intervals.OrderBy(i => i.DayOfWeek).ThenBy(i => i.StartLocalTime))
        {
            version.WeeklySchedules.Add(new DoctorWeeklySchedule
            {
                Id = Guid.NewGuid(),
                ScheduleVersionId = version.Id,
                DayOfWeek = item.DayOfWeek,
                StartLocalTime = item.StartLocalTime,
                EndLocalTime = item.EndLocalTime,
                RoomId = item.RoomId,
                ScheduleVersion = version,
                Room = activeRooms[item.RoomId]
            });
        }

        db.DoctorScheduleVersions.Add(version);
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        var response = new ScheduleVersionResponse(
            version.Id,
            version.DoctorId,
            version.ValidFrom,
            version.ValidTo,
            version.WeeklySchedules
                .OrderBy(w => w.DayOfWeek)
                .ThenBy(w => w.StartLocalTime)
                .Select(w => new ScheduleVersionIntervalResponse(
                    w.Id,
                    w.DayOfWeek,
                    w.StartLocalTime,
                    w.EndLocalTime,
                    w.RoomId,
                    activeRooms[w.RoomId].Name))
                .ToList());

        return new(ScheduleOperationStatus.Ok, response);
    }

    // Возвращает исключения врача (все или на конкретную дату).
    public async Task<ScheduleOperationResult<List<ScheduleExceptionResponse>>> GetExceptionsAsync(
        Guid doctorId,
        DateOnly? localDate,
        CancellationToken cancellationToken)
    {
        var doctorExists = await db.Doctors
            .AsNoTracking()
            .AnyAsync(d => d.Id == doctorId, cancellationToken);

        if (!doctorExists)
        {
            return new(ScheduleOperationStatus.NotFound, null, "Врач не найден.");
        }

        var query = db.DoctorScheduleExceptions
            .AsNoTracking()
            .Where(e => e.DoctorId == doctorId);

        if (localDate.HasValue)
        {
            query = query.Where(e => e.LocalDate == localDate.Value);
        }

        var items = await query
            .OrderBy(e => e.LocalDate)
            .Select(e => new ScheduleExceptionResponse(
                e.Id,
                e.DoctorId,
                e.LocalDate,
                e.Reason,
                e.Intervals
                    .OrderBy(i => i.StartLocalTime)
                    .Select(i => new ExceptionIntervalResponse(
                        i.Id,
                        i.StartLocalTime,
                        i.EndLocalTime,
                        i.RoomId,
                        i.Room.Name))
                    .ToList()))
            .ToListAsync(cancellationToken);

        return new(ScheduleOperationStatus.Ok, items);
    }

    // Атомарно создаёт или заменяет исключение на дату вместе с его интервалами.
    public async Task<ScheduleOperationResult<ScheduleExceptionResponse>> UpsertExceptionAsync(
        Guid doctorId,
        UpsertScheduleExceptionRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Reason is not null && request.Reason.Length > 500)
        {
            return new(ScheduleOperationStatus.ValidationError, null, "Причина исключения не может превышать 500 символов.");
        }

        var intervals = request.Intervals ?? [];
        var validationError = ValidateDayIntervals(intervals);
        if (validationError is not null)
        {
            return validationError;
        }

        await using var transaction = await BeginSerializableIfSupportedAsync(cancellationToken);

        var doctor = await db.Doctors.FirstOrDefaultAsync(d => d.Id == doctorId && d.IsActive, cancellationToken);
        if (doctor is null)
        {
            return new(ScheduleOperationStatus.NotFound, null, "Активный врач не найден.");
        }

        var roomIds = intervals.Select(i => i.RoomId).Distinct().ToList();
        var activeRooms = await db.Rooms
            .Where(r => roomIds.Contains(r.Id) && r.IsActive)
            .ToDictionaryAsync(r => r.Id, cancellationToken);

        if (activeRooms.Count != roomIds.Count)
        {
            return new(ScheduleOperationStatus.ValidationError, null, "Один или несколько указанных кабинетов не найдены или неактивны.");
        }

        var conflict = await FindRoomConflictOnDateAsync(doctorId, request.LocalDate, intervals, cancellationToken);
        if (conflict is not null)
        {
            return new(ScheduleOperationStatus.Conflict, null, conflict);
        }

        var saved = await SaveExceptionCoreAsync(doctor, request.LocalDate, request.Reason, intervals, activeRooms, cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return new(ScheduleOperationStatus.Ok, saved);
    }

    // Выполняет предпросмотр или подтверждённый перенос кабинета на выбранную дату через исключение.
    public async Task<ScheduleOperationResult<RoomTransferPreviewResponse>> TransferRoomForDateAsync(
        Guid doctorId,
        RoomTransferRequest request,
        CancellationToken cancellationToken)
    {
        if (request.EndLocalTime <= request.StartLocalTime)
        {
            return new(ScheduleOperationStatus.ValidationError, null, "Время окончания интервала должно быть позже времени начала.");
        }

        if (request.Reason is not null && request.Reason.Length > 500)
        {
            return new(ScheduleOperationStatus.ValidationError, null, "Причина переноса не может превышать 500 символов.");
        }

        await using var transaction = request.Confirm
            ? await BeginSerializableIfSupportedAsync(cancellationToken)
            : null;

        var doctor = await db.Doctors.FirstOrDefaultAsync(d => d.Id == doctorId && d.IsActive, cancellationToken);
        if (doctor is null)
        {
            return new(ScheduleOperationStatus.NotFound, null, "Активный врач не найден.");
        }

        var targetRoom = await db.Rooms.FirstOrDefaultAsync(r => r.Id == request.TargetRoomId && r.IsActive, cancellationToken);
        if (targetRoom is null)
        {
            return new(ScheduleOperationStatus.ValidationError, null, "Целевой кабинет не найден или неактивен.");
        }

        var currentIntervals = await GetDoctorEffectiveIntervalsForDateAsync(doctorId, request.LocalDate, cancellationToken);
        var normalizedReason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim();
        var previewState = JsonSerializer.Serialize(new
        {
            doctorId, request.LocalDate, request.StartLocalTime, request.EndLocalTime,
            request.TargetRoomId, Reason = normalizedReason,
            Intervals = currentIntervals.OrderBy(i => i.StartLocalTime)
                .ThenBy(i => i.EndLocalTime).ThenBy(i => i.RoomId)
        });
        if (request.Confirm && !MatchesPreview(request.PreviewToken, previewState))
        {
            return new(ScheduleOperationStatus.Conflict, null, "Предпросмотр отсутствует, истёк или график изменился. Запросите новый предпросмотр.");
        }

        var matchIndex = currentIntervals.FindIndex(i =>
            i.StartLocalTime == request.StartLocalTime && i.EndLocalTime == request.EndLocalTime);

        if (matchIndex < 0)
        {
            return new(ScheduleOperationStatus.NotFound, null, "Указанный рабочий интервал врача на эту дату не найден.");
        }

        var currentInterval = currentIntervals[matchIndex];
        if (currentInterval.RoomId == targetRoom.Id)
        {
            return new(ScheduleOperationStatus.ValidationError, null, "Этот кабинет уже назначен на выбранный интервал.");
        }

        var resultingRequests = new List<ExceptionIntervalRequest>(currentIntervals.Count);
        for (var i = 0; i < currentIntervals.Count; i++)
        {
            var src = currentIntervals[i];
            resultingRequests.Add(new ExceptionIntervalRequest(
                src.StartLocalTime,
                src.EndLocalTime,
                i == matchIndex ? targetRoom.Id : src.RoomId));
        }

        var conflict = await FindRoomConflictOnDateAsync(
            doctorId,
            request.LocalDate,
            [new ExceptionIntervalRequest(request.StartLocalTime, request.EndLocalTime, targetRoom.Id)],
            cancellationToken);

        if (conflict is not null)
        {
            return new(ScheduleOperationStatus.Conflict, null, conflict);
        }

        var allRoomIds = resultingRequests.Select(i => i.RoomId).Distinct().ToList();
        var roomMap = await db.Rooms
            .Where(r => allRoomIds.Contains(r.Id))
            .ToDictionaryAsync(r => r.Id, cancellationToken);

        if (!request.Confirm)
        {
            var previewIntervals = resultingRequests
                .OrderBy(i => i.StartLocalTime)
                .Select(i => new ExceptionIntervalResponse(
                    Guid.Empty,
                    i.StartLocalTime,
                    i.EndLocalTime,
                    i.RoomId,
                    roomMap[i.RoomId].Name))
                .ToList();

            return new(
                ScheduleOperationStatus.Ok,
                new RoomTransferPreviewResponse(
                    doctorId,
                    request.LocalDate,
                    currentInterval.RoomId,
                    currentInterval.RoomName,
                    targetRoom.Id,
                    targetRoom.Name,
                    request.StartLocalTime,
                    request.EndLocalTime,
                    previewIntervals,
                    Applied: false,
                    AffectedBookingsCount: 0,
                    PreviewToken: transferProtector.Protect(previewState, PreviewLifetime)));
        }

        var reason = normalizedReason ?? $"Смена кабинета: {currentInterval.RoomName} → {targetRoom.Name}";

        var saved = await SaveExceptionCoreAsync(doctor, request.LocalDate, reason, resultingRequests, roomMap, cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return new(
            ScheduleOperationStatus.Ok,
            new RoomTransferPreviewResponse(
                doctorId,
                request.LocalDate,
                currentInterval.RoomId,
                currentInterval.RoomName,
                targetRoom.Id,
                targetRoom.Name,
                request.StartLocalTime,
                request.EndLocalTime,
                saved.Intervals,
                Applied: true,
                AffectedBookingsCount: 0));
    }

    private bool MatchesPreview(string? token, string state)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        try
        {
            return string.Equals(transferProtector.Unprotect(token), state, StringComparison.Ordinal);
        }
        catch (CryptographicException)
        {
            return false;
        }
    }

    private async Task<ScheduleExceptionResponse> SaveExceptionCoreAsync(
        Doctor doctor,
        DateOnly localDate,
        string? reason,
        List<ExceptionIntervalRequest> intervals,
        Dictionary<Guid, Room> rooms,
        CancellationToken cancellationToken)
    {
        var existing = await db.DoctorScheduleExceptions
            .Include(e => e.Intervals)
            .FirstOrDefaultAsync(e => e.DoctorId == doctor.Id && e.LocalDate == localDate, cancellationToken);

        if (existing is null)
        {
            existing = new DoctorScheduleException
            {
                Id = Guid.NewGuid(),
                DoctorId = doctor.Id,
                LocalDate = localDate,
                Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
                Doctor = doctor
            };
            db.DoctorScheduleExceptions.Add(existing);
        }
        else
        {
            existing.Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
            if (existing.Intervals.Count > 0)
            {
                db.DoctorScheduleExceptionIntervals.RemoveRange(existing.Intervals);
                existing.Intervals.Clear();
            }
        }

        foreach (var item in intervals.OrderBy(i => i.StartLocalTime))
        {
            existing.Intervals.Add(new DoctorScheduleExceptionInterval
            {
                Id = Guid.NewGuid(),
                ExceptionId = existing.Id,
                StartLocalTime = item.StartLocalTime,
                EndLocalTime = item.EndLocalTime,
                RoomId = item.RoomId,
                Exception = existing,
                Room = rooms[item.RoomId]
            });
        }

        await db.SaveChangesAsync(cancellationToken);

        return new ScheduleExceptionResponse(
            existing.Id,
            existing.DoctorId,
            existing.LocalDate,
            existing.Reason,
            existing.Intervals
                .OrderBy(i => i.StartLocalTime)
                .Select(i => new ExceptionIntervalResponse(
                    i.Id,
                    i.StartLocalTime,
                    i.EndLocalTime,
                    i.RoomId,
                    rooms[i.RoomId].Name))
                .ToList());
    }

    private async Task<List<DayIntervalSnapshot>> GetDoctorEffectiveIntervalsForDateAsync(
        Guid doctorId,
        DateOnly localDate,
        CancellationToken cancellationToken)
    {
        var exception = await db.DoctorScheduleExceptions
            .AsNoTracking()
            .Where(e => e.DoctorId == doctorId && e.LocalDate == localDate)
            .Select(e => new
            {
                Intervals = e.Intervals
                    .OrderBy(i => i.StartLocalTime)
                    .Select(i => new DayIntervalSnapshot(i.StartLocalTime, i.EndLocalTime, i.RoomId, i.Room.Name))
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (exception is not null)
        {
            return exception.Intervals;
        }

        var isoDay = SlotAvailabilityService.ToIsoDayOfWeek(localDate);
        return await db.DoctorWeeklySchedules
            .AsNoTracking()
            .Where(w =>
                w.ScheduleVersion.DoctorId == doctorId &&
                w.ScheduleVersion.ValidFrom <= localDate &&
                (w.ScheduleVersion.ValidTo == null || w.ScheduleVersion.ValidTo > localDate) &&
                w.DayOfWeek == isoDay)
            .OrderBy(w => w.StartLocalTime)
            .Select(w => new DayIntervalSnapshot(w.StartLocalTime, w.EndLocalTime, w.RoomId, w.Room.Name))
            .ToListAsync(cancellationToken);
    }

    private async Task<string?> FindRoomConflictOnDateAsync(
        Guid doctorId,
        DateOnly localDate,
        List<ExceptionIntervalRequest> requestedIntervals,
        CancellationToken cancellationToken)
    {
        if (requestedIntervals.Count == 0)
        {
            return null;
        }

        var otherDoctorIds = await db.Doctors
            .AsNoTracking()
            .Where(d => d.Id != doctorId)
            .Select(d => d.Id)
            .ToListAsync(cancellationToken);

        if (otherDoctorIds.Count == 0)
        {
            return null;
        }

        var otherExceptions = await db.DoctorScheduleExceptions
            .AsNoTracking()
            .Where(e => otherDoctorIds.Contains(e.DoctorId) && e.LocalDate == localDate)
            .Select(e => new
            {
                e.DoctorId,
                Intervals = e.Intervals
                    .Select(i => new DayIntervalSnapshot(i.StartLocalTime, i.EndLocalTime, i.RoomId, i.Room.Name))
                    .ToList()
            })
            .ToDictionaryAsync(e => e.DoctorId, e => e.Intervals, cancellationToken);

        var otherWithoutException = otherDoctorIds.Where(id => !otherExceptions.ContainsKey(id)).ToList();
        var isoDay = SlotAvailabilityService.ToIsoDayOfWeek(localDate);

        var otherWeekly = otherWithoutException.Count == 0
            ? []
            : await db.DoctorWeeklySchedules
                .AsNoTracking()
                .Where(w =>
                    otherWithoutException.Contains(w.ScheduleVersion.DoctorId) &&
                    w.ScheduleVersion.ValidFrom <= localDate &&
                    (w.ScheduleVersion.ValidTo == null || w.ScheduleVersion.ValidTo > localDate) &&
                    w.DayOfWeek == isoDay)
                .Select(w => new DayIntervalSnapshot(w.StartLocalTime, w.EndLocalTime, w.RoomId, w.Room.Name))
                .ToListAsync(cancellationToken);

        var occupied = otherExceptions.Values.SelectMany(list => list).Concat(otherWeekly).ToList();

        foreach (var req in requestedIntervals)
        {
            var clash = occupied.FirstOrDefault(o =>
                o.RoomId == req.RoomId &&
                IntervalsOverlap(o.StartLocalTime, o.EndLocalTime, req.StartLocalTime, req.EndLocalTime));

            if (clash is not null)
            {
                return $"Кабинет «{clash.RoomName}» уже занят другим врачом на {localDate:yyyy-MM-dd} ({clash.StartLocalTime:HH\\:mm}–{clash.EndLocalTime:HH\\:mm}).";
            }
        }

        return null;
    }

    private static ScheduleOperationResult<ScheduleExceptionResponse>? ValidateDayIntervals(List<ExceptionIntervalRequest> intervals)
    {
        foreach (var item in intervals)
        {
            if (item.EndLocalTime <= item.StartLocalTime)
            {
                return new(ScheduleOperationStatus.ValidationError, null, "Время окончания интервала должно быть позже времени начала.");
            }
        }

        var ordered = intervals.OrderBy(i => i.StartLocalTime).ToList();
        for (var i = 1; i < ordered.Count; i++)
        {
            if (IntervalsOverlap(ordered[i - 1].StartLocalTime, ordered[i - 1].EndLocalTime, ordered[i].StartLocalTime, ordered[i].EndLocalTime))
            {
                return new(ScheduleOperationStatus.Conflict, null, "Рабочие интервалы врача в одном дне не могут пересекаться.");
            }
        }

        return null;
    }

    private async Task<IDbContextTransaction?> BeginSerializableIfSupportedAsync(CancellationToken cancellationToken)
    {
        if (!db.Database.IsRelational())
        {
            return null;
        }

        return await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
    }

    private static bool PeriodsOverlap(DateOnly startA, DateOnly? endA, DateOnly startB, DateOnly? endB)
    {
        var effectiveEndA = endA ?? DateOnly.MaxValue;
        var effectiveEndB = endB ?? DateOnly.MaxValue;
        return startA < effectiveEndB && effectiveEndA > startB;
    }

    private static bool IntervalsOverlap(TimeOnly startA, TimeOnly endA, TimeOnly startB, TimeOnly endB) =>
        startA < endB && endA > startB;

    private sealed record DayIntervalSnapshot(TimeOnly StartLocalTime, TimeOnly EndLocalTime, Guid RoomId, string RoomName);
}
