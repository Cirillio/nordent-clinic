using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Nordent.Api.Contracts.Slots;
using Nordent.Api.Services;

namespace Nordent.Api.Controllers;

[ApiController]
[Route("api/slots")]
public sealed class SlotsController(ScheduleSlotsService service, ILogger<SlotsController> logger) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(SlotsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<SlotsResponse>> GetAsync(
        [FromQuery, Required] Guid? doctorId,
        [FromQuery, Required] Guid? serviceId,
        [FromQuery, Required] DateOnly? date,
        CancellationToken cancellationToken)
    {
        if (doctorId == Guid.Empty || serviceId == Guid.Empty || date <= DateOnly.MinValue || date >= DateOnly.MaxValue)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Некорректные параметры расписания." });
        try
        {
            return Ok(await service.GetAsync(doctorId!.Value, serviceId!.Value, date!.Value, cancellationToken));
        }
        catch (SqlException exception)
        {
            logger.LogError(exception, "Failed to read the schedule from SQL Server.");
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Расписание временно недоступно.");
        }
        catch (InvalidOperationException exception)
        {
            logger.LogError(exception, "Invalid schedule data.");
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Расписание временно недоступно.");
        }
    }
}
