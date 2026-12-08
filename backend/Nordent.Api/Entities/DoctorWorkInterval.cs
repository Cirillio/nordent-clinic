namespace Nordent.Api.Entities;

// Дата и время задаются в часовом поясе клиники, Asia/Novosibirsk.
public class DoctorWorkInterval
{
    public Guid Id { get; set; }
    public Guid DoctorId { get; set; }
    public DateOnly Date { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
}
