using Microsoft.EntityFrameworkCore;
using Nordent.Api.Contracts.Rooms;
using Nordent.Api.Data;

namespace Nordent.Api.Services;

// Возвращает список активных кабинетов клиники.
public sealed class RoomCatalogService(AppDbContext db)
{
    public Task<List<RoomResponse>> GetActiveAsync(CancellationToken cancellationToken) =>
        db.Rooms
            .AsNoTracking()
            .Where(room => room.IsActive)
            .OrderBy(room => room.Name)
            .ThenBy(room => room.Id)
            .Select(room => new RoomResponse(room.Id, room.Name))
            .ToListAsync(cancellationToken);
}
