using Microsoft.EntityFrameworkCore;
using Nordent.Api.Contracts.Doctors;
using Nordent.Api.Data;

namespace Nordent.Api.Services;

public sealed class DoctorCatalogService(AppDbContext db)
{
    public Task<List<DoctorResponse>> GetActiveAsync(Guid? serviceId, CancellationToken cancellationToken)
    {
        var doctors = db.Doctors.Where(doctor => doctor.IsActive);

        if (serviceId.HasValue)
        {
            doctors = doctors.Where(doctor => db.DoctorServices.Any(link =>
                link.DoctorId == doctor.Id && link.ServiceId == serviceId.Value &&
                db.Services.Any(service => service.Id == link.ServiceId && service.IsActive)));
        }

        return doctors
            .OrderBy(doctor => doctor.Name)
            .ThenBy(doctor => doctor.Id)
            .Select(doctor => new DoctorResponse(doctor.Id, doctor.Name))
            .ToListAsync(cancellationToken);
    }
}
