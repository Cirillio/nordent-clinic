namespace Nordent.Api.Contracts.Schedules;

public sealed record ScheduleIntervalRequest(
    byte DayOfWeek,
    TimeOnly StartLocalTime,
    TimeOnly EndLocalTime,
    Guid RoomId);

public sealed record CreateScheduleVersionRequest(
    DateOnly ValidFrom,
    DateOnly? ValidTo,
    List<ScheduleIntervalRequest> Intervals);

public sealed record ScheduleVersionIntervalResponse(
    Guid Id,
    byte DayOfWeek,
    TimeOnly StartLocalTime,
    TimeOnly EndLocalTime,
    Guid RoomId,
    string RoomName);

public sealed record ScheduleVersionResponse(
    Guid Id,
    Guid DoctorId,
    DateOnly ValidFrom,
    DateOnly? ValidTo,
    List<ScheduleVersionIntervalResponse> Intervals);

public sealed record ExceptionIntervalRequest(
    TimeOnly StartLocalTime,
    TimeOnly EndLocalTime,
    Guid RoomId);

public sealed record UpsertScheduleExceptionRequest(
    DateOnly LocalDate,
    string? Reason,
    List<ExceptionIntervalRequest> Intervals);

public sealed record ExceptionIntervalResponse(
    Guid Id,
    TimeOnly StartLocalTime,
    TimeOnly EndLocalTime,
    Guid RoomId,
    string RoomName);

public sealed record ScheduleExceptionResponse(
    Guid Id,
    Guid DoctorId,
    DateOnly LocalDate,
    string? Reason,
    List<ExceptionIntervalResponse> Intervals);

public sealed record RoomTransferRequest(
    DateOnly LocalDate,
    TimeOnly StartLocalTime,
    TimeOnly EndLocalTime,
    Guid TargetRoomId,
    string? Reason,
    bool Confirm,
    string? PreviewToken = null);

public sealed record RoomTransferPreviewResponse(
    Guid DoctorId,
    DateOnly LocalDate,
    Guid FromRoomId,
    string FromRoomName,
    Guid ToRoomId,
    string ToRoomName,
    TimeOnly StartLocalTime,
    TimeOnly EndLocalTime,
    List<ExceptionIntervalResponse> ResultingDayIntervals,
    bool Applied,
    int AffectedBookingsCount,
    string? PreviewToken = null);
