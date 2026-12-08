namespace Nordent.Api.Entities;

// Представляет кабинет, который можно назначить врачу на рабочий интервал.
public sealed class Room
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public bool IsActive { get; set; }
}
