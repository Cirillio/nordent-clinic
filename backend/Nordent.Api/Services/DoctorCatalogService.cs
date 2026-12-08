using Microsoft.EntityFrameworkCore;
using Nordent.Api.Contracts.Doctors;
using Nordent.Api.Data;

namespace Nordent.Api.Services;

// Получает доступных врачей для выбранной услуги.
public sealed class DoctorCatalogService(AppDbContext db)
{
    // Отличает отсутствующую услугу от существующей услуги без доступных врачей.
    public async Task<List<DoctorResponse>?> GetByServiceAsync(Guid serviceId, CancellationToken cancellationToken)
    {
        var activeService = await db.Services.AnyAsync(service => service.Id == serviceId && service.IsActive, cancellationToken);
        if (!activeService)
        {
            return null;
        }

        return await db.DoctorServices
            .Where(link => link.ServiceId == serviceId && link.Service.IsActive && link.Doctor.IsActive)
            .OrderBy(link => link.Doctor.FullName)
            .ThenBy(link => link.DoctorId)
            .Select(link => new DoctorResponse(link.DoctorId, link.Doctor.FullName, link.Doctor.Specialty, link.DurationMinutes))
            .ToListAsync(cancellationToken);
    }
}
