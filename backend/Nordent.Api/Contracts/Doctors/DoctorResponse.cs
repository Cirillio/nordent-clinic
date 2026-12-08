namespace Nordent.Api.Contracts.Doctors;

// Показывает врача и длительность выбранной услуги без раскрытия структуры хранения.
public sealed record DoctorResponse(Guid Id, string FullName, string Specialty, int DurationMinutes);
