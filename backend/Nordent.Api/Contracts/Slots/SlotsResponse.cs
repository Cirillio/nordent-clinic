namespace Nordent.Api.Contracts.Slots;

public sealed record ScheduleSlotResponse(DateTimeOffset StartAt, DateTimeOffset EndAt);

// Окна учитывают расписание и записи на момент запроса; удержания не проверяются.
public sealed record SlotsResponse(
    string TimeZone,
    string AvailabilityScope,
    string Notice,
    IReadOnlyList<ScheduleSlotResponse> Slots);
