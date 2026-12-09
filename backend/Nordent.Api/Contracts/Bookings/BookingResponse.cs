namespace Nordent.Api.Contracts.Bookings;

// Контактные данные пациента в ответе не повторяются.
public sealed record BookingResponse(Guid Id, Guid DoctorId, Guid ServiceId,
    DateTimeOffset StartAtUtc, DateTimeOffset EndAtUtc, string Status);
