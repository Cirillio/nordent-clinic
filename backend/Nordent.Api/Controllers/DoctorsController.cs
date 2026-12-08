using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Nordent.Api.Contracts.Doctors;
using Nordent.Api.Services;

namespace Nordent.Api.Controllers;

[ApiController]
[Route("api/doctors")]
public sealed class DoctorsController(DoctorCatalogService catalog, ILogger<DoctorsController> logger) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(List<DoctorResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<List<DoctorResponse>>> GetAsync([FromQuery] Guid? serviceId, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await catalog.GetActiveAsync(serviceId, cancellationToken));
        }
        catch (SqlException exception)
        {
            logger.LogError(exception, "Failed to read the doctor catalog from SQL Server.");
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Каталог врачей временно недоступен.");
        }
    }
}
