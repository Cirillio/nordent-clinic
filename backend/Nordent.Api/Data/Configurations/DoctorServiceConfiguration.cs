using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nordent.Api.Entities;

namespace Nordent.Api.Data.Configurations;

public class DoctorServiceConfiguration : IEntityTypeConfiguration<DoctorService>
{
    public void Configure(EntityTypeBuilder<DoctorService> builder)
    {
        builder.ToTable("DoctorServices");
        builder.HasKey(link => new { link.DoctorId, link.ServiceId });
        builder.HasOne<Doctor>().WithMany().HasForeignKey(link => link.DoctorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Service>().WithMany().HasForeignKey(link => link.ServiceId).OnDelete(DeleteBehavior.Restrict);
    }
}
