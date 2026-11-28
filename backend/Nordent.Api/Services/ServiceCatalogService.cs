using Microsoft.EntityFrameworkCore;
using Nordent.Api.Contracts.Services;
using Nordent.Api.Data;

namespace Nordent.Api.Services;

// Предоставляет сценарии каталога независимо от способа HTTP-публикации.
public sealed class ServiceCatalogService(AppDbContext db)
{
    // Позволяет открыть конкретную услугу, не раскрывая скрытые позиции каталога.
    public Task<ServiceResponse?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return db.Services
            .Where(service => service.Id == id && service.IsActive)
            .Select(service => new ServiceResponse(
                service.Id,
                service.Name,
                service.Price,
                service.IsStartingPrice,
                service.DurationMinutes))
            .FirstOrDefaultAsync(cancellationToken);
    }

    // Возвращает доступный пациенту каталог без загрузки внутренних полей сущности.
    public Task<List<ServiceResponse>> GetActiveAsync(CancellationToken cancellationToken)
    {
        return db.Services
            .Where(service => service.IsActive)
            .OrderBy(service => service.Name)
            .ThenBy(service => service.Id)
            .Select(service => new ServiceResponse(
                service.Id,
                service.Name,
                service.Price,
                service.IsStartingPrice,
                service.DurationMinutes))
            .ToListAsync(cancellationToken);
    }
}
