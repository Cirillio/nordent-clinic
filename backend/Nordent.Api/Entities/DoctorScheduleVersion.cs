namespace Nordent.Api.Entities;

// Определяет период действия повторяющегося недельного графика врача в местной дате клиники.
public sealed class DoctorScheduleVersion
{
    public Guid Id { get; set; }
    public Guid DoctorId { get; set; }
    public DateOnly ValidFrom { get; set; }
    public DateOnly? ValidTo { get; set; }
    public required Doctor Doctor { get; set; }
    public ICollection<DoctorWeeklySchedule> WeeklySchedules { get; set; } = [];
}
