namespace Nordent.Api.Entities;

// Описывает услугу каталога с ценой и длительностью для планирования записи.
public class Service
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public decimal Price { get; set; }
    public bool IsStartingPrice { get; set; }
    public int DurationMinutes { get; set; }
    public bool IsActive { get; set; }
}
