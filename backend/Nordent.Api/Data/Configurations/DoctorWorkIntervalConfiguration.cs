using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nordent.Api.Entities;

namespace Nordent.Api.Data.Configurations;

public class DoctorWorkIntervalConfiguration : IEntityTypeConfiguration<DoctorWorkInterval>
{
    public void Configure(EntityTypeBuilder<DoctorWorkInterval> builder)
    {
        builder.ToTable("DoctorWorkIntervals", table =>
        {
            table.HasCheckConstraint("CK_DoctorWorkIntervals_TimeOrder", "[StartTime] < [EndTime]");
            // EF использует совместимый с SQL Server OUTPUT при наличии триггера.
            table.HasTrigger("TR_DoctorWorkIntervals_NoOverlap");
        });
        builder.HasKey(interval => interval.Id);
        builder.HasOne<Doctor>().WithMany().HasForeignKey(interval => interval.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(interval => new { interval.DoctorId, interval.Date, interval.StartTime });
    }
}
