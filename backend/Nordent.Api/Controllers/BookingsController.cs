using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Nordent.Api.Contracts.Bookings;
using Nordent.Api.Services;

namespace Nordent.Api.Controllers;

[ApiController]
[Route("api/bookings")]
public sealed class BookingsController(BookingCreationService service, ILogger<BookingsController> logger) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(BookingResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<BookingResponse>> CreateAsync(CreateBookingRequest request, CancellationToken cancellationToken)
    {
        if (!BookingCreationService.ValidRequest(request))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Некорректные данные записи." });
        try
        {
            var booking = await service.CreateAsync(request, cancellationToken);
            if (booking is null)
                return Conflict(new ProblemDetails { Status = 409, Title = "Выбранное время недоступно." });
            return StatusCode(StatusCodes.Status201Created, booking);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 50002 or 50003 })
        {
            return Conflict(new ProblemDetails { Status = 409, Title = "Выбранное время недоступно." });
        }
        catch (SqlException exception) when (exception.Number is 50002 or 50003)
        {
            return Conflict(new ProblemDetails { Status = 409, Title = "Выбранное время недоступно." });
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException)
        {
            logger.LogError("Ошибка базы данных при создании записи.");
            return Problem(statusCode: 503, title: "Запись временно недоступна.");
        }
        catch (SqlException)
        {
            logger.LogError("Ошибка базы данных при создании записи.");
            return Problem(statusCode: 503, title: "Запись временно недоступна.");
        }
    }
}
