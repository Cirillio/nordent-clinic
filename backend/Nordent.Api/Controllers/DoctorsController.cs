using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Nordent.Api.Contracts.Doctors;
using Nordent.Api.Services;

namespace Nordent.Api.Controllers;

// Предоставляет пациенту врачей, доступных для выбранной услуги.
[ApiController]
[Route("api/doctors")]
public sealed class DoctorsController(DoctorCatalogService catalog, ILogger<DoctorsController> logger) : ControllerBase
{
    // Различает некорректный запрос, отсутствие услуги и временный сбой SQL.
    [HttpGet(Name = "GetDoctors")]
    [ProducesResponseType(typeof(List<DoctorResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<List<DoctorResponse>>> GetAsync([FromQuery] Guid? serviceId, CancellationToken cancellationToken)
    {
        if (serviceId is null || serviceId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(serviceId), "Укажите идентификатор услуги.");
            return ValidationProblem(ModelState);
        }

        try
        {
            var doctors = await catalog.GetByServiceAsync(serviceId.Value, cancellationToken);
            return doctors is null ? NotFound() : Ok(doctors);
        }
        catch (SqlException exception)
        {
            logger.LogError(exception, "Failed to read doctors from SQL Server.");
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Список врачей временно недоступен.");
        }
    }
}
