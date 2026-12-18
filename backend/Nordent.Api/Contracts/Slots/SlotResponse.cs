namespace Nordent.Api.Contracts.Slots;

// Представляет одно доступное начало приёма в локальном времени клиники и UTC.
public sealed record SlotItemResponse(
    Guid DoctorId,
    string DoctorFullName,
    Guid RoomId,
    string RoomName,
    TimeOnly StartLocalTime,
    TimeOnly EndLocalTime,
    DateTimeOffset StartAtUtc,
    DateTimeOffset EndAtUtc,
    int DurationMinutes);

// Возвращает рассчитанные свободные окна по услуге на выбранную местную дату.
public sealed record AvailableSlotsResponse(
    Guid ServiceId,
    DateOnly Date,
    string TimeZone,
    List<SlotItemResponse> Slots);
