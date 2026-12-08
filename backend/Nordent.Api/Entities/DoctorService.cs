namespace Nordent.Api.Entities;

// Фиксирует согласованную длительность услуги у конкретного врача.
public sealed class DoctorService
{
    public Guid DoctorId { get; set; }
    public Guid ServiceId { get; set; }
    public int DurationMinutes { get; set; }
    public required Doctor Doctor { get; set; }
    public required Service Service { get; set; }
}
