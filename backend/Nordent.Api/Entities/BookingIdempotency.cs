namespace Nordent.Api.Entities;

// Снимок первого успешного ответа не содержит контактов пациента.
public class BookingIdempotency
{
    public Guid Key { get; set; }
    public required byte[] RequestDigest { get; set; }
    public Guid BookingId { get; set; }
    public Guid DoctorId { get; set; }
    public Guid ServiceId { get; set; }
    public DateTimeOffset StartAtUtc { get; set; }
    public DateTimeOffset EndAtUtc { get; set; }
    public required string OriginalStatus { get; set; }
}
