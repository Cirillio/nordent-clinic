namespace Nordent.Api.Entities;

public class Doctor
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public bool IsActive { get; set; }
}
