using System.ComponentModel.DataAnnotations;

namespace Nordent.Api.Contracts.Bookings;

public sealed class CreateBookingRequest
{
    [Required] public Guid? DoctorId { get; init; }
    [Required] public Guid? ServiceId { get; init; }
    [Required] public DateTimeOffset? StartAt { get; init; }
    [Required, StringLength(150, MinimumLength = 1)] public string? PatientName { get; init; }
    [Required, StringLength(32, MinimumLength = 1)] public string? PatientPhone { get; init; }
}
