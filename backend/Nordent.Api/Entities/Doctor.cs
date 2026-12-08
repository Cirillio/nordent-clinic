namespace Nordent.Api.Entities;

// Представляет врача, доступного для назначения услуг и будущих приёмов.
public sealed class Doctor
{
    public Guid Id { get; set; }
    public required string FullName { get; set; }
    public required string Specialty { get; set; }
    public bool IsActive { get; set; }
}
