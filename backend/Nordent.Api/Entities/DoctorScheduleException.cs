namespace Nordent.Api.Entities;

// Представляет разовое исключение в графике врача на конкретную местную дату.
public sealed class DoctorScheduleException
{
    public Guid Id { get; set; }
    public Guid DoctorId { get; set; }
    public DateOnly LocalDate { get; set; }
    public string? Reason { get; set; }
    public required Doctor Doctor { get; set; }
    public ICollection<DoctorScheduleExceptionInterval> Intervals { get; set; } = [];
}
