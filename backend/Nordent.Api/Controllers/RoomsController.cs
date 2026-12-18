using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Nordent.Api.Contracts.Rooms;
using Nordent.Api.Services;

namespace Nordent.Api.Controllers;

// Предоставляет список активных кабинетов клиники.
[ApiController]
[Route("api/rooms")]
public sealed class RoomsController(RoomCatalogService catalog, ILogger<RoomsController> logger) : ControllerBase
{
    [HttpGet(Name = "GetRooms")]
    [ProducesResponseType(typeof(List<RoomResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<List<RoomResponse>>> GetAsync(CancellationToken cancellationToken)
    {
        try
        {
            var rooms = await catalog.GetActiveAsync(cancellationToken);
            return Ok(rooms);
        }
        catch (SqlException exception)
        {
            logger.LogError(exception, "Failed to read rooms from SQL Server.");
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Список кабинетов временно недоступен.");
        }
    }
}
