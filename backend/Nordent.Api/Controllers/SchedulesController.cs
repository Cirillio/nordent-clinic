using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Nordent.Api.Contracts.Schedules;
using Nordent.Api.Services;

namespace Nordent.Api.Controllers;

// Предоставляет операции управления недельным графиком, исключениями и переносом кабинета врача.
[ApiController]
[Authorize(Policy = "Staff")]
[Route("api/doctors/{doctorId}/schedules")]
public sealed class SchedulesController(ScheduleManagementService schedules, ILogger<SchedulesController> logger) : ControllerBase
{
    [HttpGet("versions", Name = "GetDoctorScheduleVersions")]
    [ProducesResponseType(typeof(List<ScheduleVersionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<List<ScheduleVersionResponse>>> GetVersionsAsync(Guid doctorId, CancellationToken cancellationToken)
    {
        if (doctorId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(doctorId), "Укажите идентификатор врача.");
            return ValidationProblem(ModelState);
        }

        try
        {
            var result = await schedules.GetVersionsAsync(doctorId, cancellationToken);
            return MapResult(result);
        }
        catch (SqlException exception)
        {
            logger.LogError(exception, "Failed to read schedule versions for doctor {DoctorId}.", doctorId);
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Расписание временно недоступно.");
        }
    }

    [HttpPost("versions", Name = "CreateDoctorScheduleVersion")]
    [ProducesResponseType(typeof(ScheduleVersionResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ScheduleVersionResponse>> CreateVersionAsync(
        Guid doctorId,
        [FromBody] CreateScheduleVersionRequest request,
        CancellationToken cancellationToken)
    {
        if (doctorId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(doctorId), "Укажите идентификатор врача.");
            return ValidationProblem(ModelState);
        }

        try
        {
            var result = await schedules.CreateVersionAsync(doctorId, request, cancellationToken);
            if (result.Status == ScheduleOperationStatus.Ok)
            {
                return CreatedAtRoute("GetDoctorScheduleVersions", new { doctorId }, result.Data);
            }

            return MapResult(result);
        }
        catch (SqlException exception)
        {
            logger.LogError(exception, "Failed to create schedule version for doctor {DoctorId}.", doctorId);
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Сохранение графика временно недоступно.");
        }
    }

    [HttpGet("exceptions", Name = "GetDoctorScheduleExceptions")]
    [ProducesResponseType(typeof(List<ScheduleExceptionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<List<ScheduleExceptionResponse>>> GetExceptionsAsync(
        Guid doctorId,
        [FromQuery] DateOnly? date,
        CancellationToken cancellationToken)
    {
        if (doctorId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(doctorId), "Укажите идентификатор врача.");
            return ValidationProblem(ModelState);
        }

        try
        {
            var result = await schedules.GetExceptionsAsync(doctorId, date, cancellationToken);
            return MapResult(result);
        }
        catch (SqlException exception)
        {
            logger.LogError(exception, "Failed to read schedule exceptions for doctor {DoctorId}.", doctorId);
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Исключения расписания временно недоступны.");
        }
    }

    [HttpPut("exceptions", Name = "UpsertDoctorScheduleException")]
    [ProducesResponseType(typeof(ScheduleExceptionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ScheduleExceptionResponse>> UpsertExceptionAsync(
        Guid doctorId,
        [FromBody] UpsertScheduleExceptionRequest request,
        CancellationToken cancellationToken)
    {
        if (doctorId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(doctorId), "Укажите идентификатор врача.");
            return ValidationProblem(ModelState);
        }

        try
        {
            var result = await schedules.UpsertExceptionAsync(doctorId, request, cancellationToken);
            return MapResult(result);
        }
        catch (SqlException exception)
        {
            logger.LogError(exception, "Failed to save schedule exception for doctor {DoctorId}.", doctorId);
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Сохранение исключения временно недоступно.");
        }
    }

    [HttpPost("room-transfer", Name = "TransferDoctorRoomForDate")]
    [ProducesResponseType(typeof(RoomTransferPreviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<RoomTransferPreviewResponse>> TransferRoomAsync(
        Guid doctorId,
        [FromBody] RoomTransferRequest request,
        CancellationToken cancellationToken)
    {
        if (doctorId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(doctorId), "Укажите идентификатор врача.");
            return ValidationProblem(ModelState);
        }

        try
        {
            var result = await schedules.TransferRoomForDateAsync(doctorId, request, cancellationToken);
            return MapResult(result);
        }
        catch (SqlException exception)
        {
            logger.LogError(exception, "Failed to transfer room for doctor {DoctorId}.", doctorId);
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Перенос кабинета временно недоступен.");
        }
    }

    private ActionResult<T> MapResult<T>(ScheduleOperationResult<T> result) =>
        result.Status switch
        {
            ScheduleOperationStatus.Ok => Ok(result.Data),
            ScheduleOperationStatus.NotFound => NotFound(new ProblemDetails { Title = result.ErrorMessage ?? "Ресурс не найден." }),
            ScheduleOperationStatus.ValidationError => BadRequest(new ProblemDetails { Title = result.ErrorMessage ?? "Некорректные параметры запроса." }),
            ScheduleOperationStatus.Conflict => Conflict(new ProblemDetails { Title = result.ErrorMessage ?? "Конфликт расписания." }),
            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
}
