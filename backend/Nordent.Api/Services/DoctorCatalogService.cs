using Microsoft.EntityFrameworkCore;
using Nordent.Api.Contracts.Doctors;
using Nordent.Api.Data;

namespace Nordent.Api.Services;

public sealed class DoctorCatalogService(AppDbContext db)
{
    public Task<List<DoctorResponse>> GetActiveAsync(CancellationToken cancellationToken)
    {
        return db.Doctors
            .Where(doctor => doctor.IsActive)
            .OrderBy(doctor => doctor.Name)
            .ThenBy(doctor => doctor.Id)
            .Select(doctor => new DoctorResponse(doctor.Id, doctor.Name))
            .ToListAsync(cancellationToken);
    }
}
