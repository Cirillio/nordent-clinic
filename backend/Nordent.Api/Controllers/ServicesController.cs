using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Nordent.Api.Contracts.Services;
using Nordent.Api.Services;

namespace Nordent.Api.Controllers;

[ApiController]
[Route("api/services")]
public sealed class ServicesController(
    ServiceCatalogService catalog,
    ILogger<ServicesController> logger) : ControllerBase
{
    // Отличает некорректный ID от отсутствующей услуги и сбоя хранилища.
    [HttpGet("{id}", Name = "GetServiceById")]
    [ProducesResponseType(typeof(ServiceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ServiceResponse>> GetByIdAsync(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            var service = await catalog.GetActiveByIdAsync(id, cancellationToken);
            if (service is null)
            {
                return NotFound();
            }

            return Ok(service);
        }
        catch (SqlException exception)
        {
            logger.LogError(exception, "Failed to read a service from SQL Server.");

            return Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Каталог услуг временно недоступен.");
        }
    }

    [HttpGet(Name = "GetServices")]
    [ProducesResponseType(typeof(List<ServiceResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<List<ServiceResponse>>> GetAsync(CancellationToken cancellationToken)
    {
        try
        {
            var services = await catalog.GetActiveAsync(cancellationToken);

            return Ok(services);
        }
        catch (SqlException exception)
        {
            logger.LogError(exception, "Failed to read the service catalog from SQL Server.");

            return Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Каталог услуг временно недоступен.");
        }
    }
}
