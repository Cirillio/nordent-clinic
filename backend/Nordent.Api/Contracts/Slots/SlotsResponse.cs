namespace Nordent.Api.Contracts.Slots;

public sealed record ScheduleSlotResponse(DateTimeOffset StartAt, DateTimeOffset EndAt);

// Окна отражают только расписание: записи и удержания не проверяются.
public sealed record SlotsResponse(
    string TimeZone,
    string AvailabilityScope,
    string Notice,
    IReadOnlyList<ScheduleSlotResponse> Slots);
