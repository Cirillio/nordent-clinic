namespace Nordent.Api.Entities;

// Задаёт рабочий интервал и кабинет внутри исключения; пустой набор закрывает день.
public sealed class DoctorScheduleExceptionInterval
{
    public Guid Id { get; set; }
    public Guid ExceptionId { get; set; }
    public TimeOnly StartLocalTime { get; set; }
    public TimeOnly EndLocalTime { get; set; }
    public Guid RoomId { get; set; }
    public required DoctorScheduleException Exception { get; set; }
    public required Room Room { get; set; }
}
