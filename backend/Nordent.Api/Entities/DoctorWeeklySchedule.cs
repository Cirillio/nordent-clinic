namespace Nordent.Api.Entities;

// Описывает один рабочий интервал врача и назначенный кабинет внутри версии недельного графика.
public sealed class DoctorWeeklySchedule
{
    public Guid Id { get; set; }
    public Guid ScheduleVersionId { get; set; }
    public byte DayOfWeek { get; set; }
    public TimeOnly StartLocalTime { get; set; }
    public TimeOnly EndLocalTime { get; set; }
    public Guid RoomId { get; set; }
    public required DoctorScheduleVersion ScheduleVersion { get; set; }
    public required Room Room { get; set; }
}
