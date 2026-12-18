using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Nordent.Api.Contracts.Slots;
using Nordent.Api.Services;

namespace Nordent.Api.Controllers;

// Рассчитывает свободные 15-минутные окна для услуги на выбранную дату клиники.
[ApiController]
[Route("api/slots")]
public sealed class SlotsController(SlotAvailabilityService availability, ILogger<SlotsController> logger) : ControllerBase
{
    [HttpGet(Name = "GetAvailableSlots")]
    [ProducesResponseType(typeof(AvailableSlotsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<AvailableSlotsResponse>> GetAsync(
        [FromQuery] Guid? serviceId,
        [FromQuery] DateOnly? date,
        [FromQuery] Guid? doctorId,
        CancellationToken cancellationToken)
    {
        if (serviceId is null || serviceId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(serviceId), "Укажите идентификатор услуги.");
        }

        if (date is null)
        {
            ModelState.AddModelError(nameof(date), "Укажите местную дату клиники в формате YYYY-MM-DD.");
        }

        if (doctorId.HasValue && doctorId.Value == Guid.Empty)
        {
            ModelState.AddModelError(nameof(doctorId), "Идентификатор врача не может быть пустым.");
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        try
        {
            var result = await availability.GetAvailableSlotsAsync(serviceId!.Value, date!.Value, doctorId, cancellationToken);
            return result.Status switch
            {
                SlotLookupStatus.Ok => Ok(result.Data),
                SlotLookupStatus.ServiceNotFound => NotFound(new ProblemDetails { Title = "Активная услуга не найдена." }),
                SlotLookupStatus.DoctorNotFound => NotFound(new ProblemDetails { Title = "Активный врач для выбранной услуги не найден." }),
                _ => StatusCode(StatusCodes.Status500InternalServerError)
            };
        }
        catch (SqlException exception)
        {
            logger.LogError(exception, "Failed to calculate available slots from SQL Server.");
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Расчёт свободных окон временно недоступен.");
        }
    }
}
