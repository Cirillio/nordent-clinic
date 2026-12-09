using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Nordent.Api.Contracts.Bookings;
using Nordent.Api.Data;
using Nordent.Api.Entities;

namespace Nordent.Api.Services;

public sealed class BookingCreationService(AppDbContext db)
{
    private static readonly TimeZoneInfo ClinicZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Novosibirsk");

    public static bool ValidRequest(CreateBookingRequest request)
    {
        if (request.DoctorId is null || request.DoctorId == Guid.Empty ||
            request.ServiceId is null || request.ServiceId == Guid.Empty || request.StartAt is null ||
            string.IsNullOrWhiteSpace(request.PatientName) || string.IsNullOrWhiteSpace(request.PatientPhone))
            return false;
        var start = request.StartAt.Value;
        var local = start.DateTime;
        return local.Year is > 1 and < 9999 && local.Second == 0 && local.Millisecond == 0 &&
               local.Ticks % TimeSpan.TicksPerMinute == 0 && local.Minute % 15 == 0 &&
               !ClinicZone.IsInvalidTime(local) && !ClinicZone.IsAmbiguousTime(local) &&
               start.Offset == ClinicZone.GetUtcOffset(local);
    }

    // Все проверки и запись находятся в одной транзакции. Блокировка врача
    // сериализует создание записей для одного врача, а Serializable удерживает
    // прочитанные строки и диапазоны расписания до завершения транзакции.
    public async Task<BookingResponse?> CreateAsync(CreateBookingRequest request, Guid idempotencyKey, CancellationToken cancellationToken)
    {
        var doctorId = request.DoctorId!.Value;
        var serviceId = request.ServiceId!.Value;
        var start = request.StartAt!.Value;
        var localStart = start.DateTime;
        var startUtc = start.ToUniversalTime();
        var patientName = request.PatientName!.Trim();
        var patientPhone = request.PatientPhone!.Trim();
        var digest = RequestDigest(doctorId, serviceId, startUtc, patientName, patientPhone);
        var date = DateOnly.FromDateTime(localStart);
        var time = TimeOnly.FromDateTime(localStart);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        // Lock even an absent key via the primary-key range before locking a doctor.
        var previous = await db.Set<BookingIdempotency>()
            .FromSqlInterpolated($"SELECT * FROM dbo.BookingIdempotencies WITH (UPDLOCK, HOLDLOCK) WHERE [Key] = {idempotencyKey}")
            .SingleOrDefaultAsync(cancellationToken);
        if (previous is not null)
        {
            if (!CryptographicOperations.FixedTimeEquals(previous.RequestDigest, digest)) return null;
            var replay = new BookingResponse(previous.BookingId, previous.DoctorId, previous.ServiceId,
                previous.StartAtUtc, previous.EndAtUtc, previous.OriginalStatus);
            await transaction.CommitAsync(cancellationToken);
            return replay;
        }
        var doctor = await db.Set<Doctor>()
            .FromSqlInterpolated($"SELECT * FROM dbo.Doctors WITH (UPDLOCK, HOLDLOCK) WHERE Id = {doctorId}")
            .SingleOrDefaultAsync(cancellationToken);
        if (doctor is null || !doctor.IsActive) return null;

        var service = await db.Set<Service>().SingleOrDefaultAsync(s => s.Id == serviceId && s.IsActive, cancellationToken);
        if (service is null || !await db.Set<DoctorService>().AnyAsync(
                link => link.DoctorId == doctorId && link.ServiceId == serviceId, cancellationToken)) return null;

        if (service.DurationMinutes <= 0 || service.DurationMinutes >= 24 * 60) return null;
        var endLocal = localStart.AddMinutes(service.DurationMinutes);
        if (DateOnly.FromDateTime(endLocal) != date || ClinicZone.IsInvalidTime(endLocal) || ClinicZone.IsAmbiguousTime(endLocal)) return null;
        var endTime = TimeOnly.FromDateTime(endLocal);
        if (!await db.Set<DoctorWorkInterval>().AnyAsync(interval => interval.DoctorId == doctorId && interval.Date == date &&
                interval.StartTime <= time && interval.EndTime >= endTime, cancellationToken)) return null;

        var endUtc = new DateTimeOffset(endLocal, ClinicZone.GetUtcOffset(endLocal)).ToUniversalTime();
        if (await db.Set<Booking>().AnyAsync(booking => booking.DoctorId == doctorId &&
                booking.Status != BookingStatus.Cancelled && booking.StartAtUtc < endUtc && booking.EndAtUtc > startUtc,
                cancellationToken)) return null;

        var booking = new Booking
        {
            Id = Guid.NewGuid(), DoctorId = doctorId, ServiceId = serviceId,
            StartAtUtc = startUtc, EndAtUtc = endUtc,
            PatientName = patientName, PatientPhone = patientPhone,
            Status = BookingStatus.Confirmed
        };
        db.Set<Booking>().Add(booking);
        db.Set<BookingIdempotency>().Add(new BookingIdempotency
        {
            Key = idempotencyKey, RequestDigest = digest, BookingId = booking.Id, DoctorId = doctorId, ServiceId = serviceId,
            StartAtUtc = startUtc, EndAtUtc = endUtc, OriginalStatus = booking.Status.ToString()
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new BookingResponse(booking.Id, doctorId, serviceId, startUtc, endUtc, booking.Status.ToString());
    }

    // Length-prefixed UTF-8 fields prevent ambiguous concatenation; version allows future evolution.
    private static byte[] RequestDigest(Guid doctorId, Guid serviceId, DateTimeOffset startUtc, string name, string phone)
    {
        using var buffer = new MemoryStream();
        using (var writer = new BinaryWriter(buffer, Encoding.UTF8, leaveOpen: true))
        {
            writer.Write((byte)1);
            writer.Write(doctorId.ToByteArray());
            writer.Write(serviceId.ToByteArray());
            writer.Write(startUtc.Ticks);
            writer.Write(name);
            writer.Write(phone);
        }
        return SHA256.HashData(buffer.ToArray());
    }
}
