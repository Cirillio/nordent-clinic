namespace Nordent.Api.Entities;

// Контакт фиксируется на момент записи; интервалы хранятся в UTC.
public class Booking
{
    public Guid Id { get; set; }
    public Guid DoctorId { get; set; }
    public Guid ServiceId { get; set; }
    public DateTimeOffset StartAtUtc { get; set; }
    public DateTimeOffset EndAtUtc { get; set; }
    public required string PatientName { get; set; }
    public required string PatientPhone { get; set; }
    public BookingStatus Status { get; set; }
}

public enum BookingStatus : byte
{
    Confirmed = 2,
    Cancelled = 3
}
