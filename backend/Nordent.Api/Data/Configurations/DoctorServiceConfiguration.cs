using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nordent.Api.Entities;

namespace Nordent.Api.Data.Configurations;

// Защищает однозначность и длительность услуги у каждого врача.
public sealed class DoctorServiceConfiguration : IEntityTypeConfiguration<DoctorService>
{
    // Запрещает дубли пар, некорректные нормативы и удаление связанных справочников.
    public void Configure(EntityTypeBuilder<DoctorService> builder)
    {
        builder.ToTable("DoctorServices", table => table.HasCheckConstraint(
            "CK_DoctorServices_DurationMinutes", "[DurationMinutes] > 0 AND [DurationMinutes] % 15 = 0"));
        builder.HasKey(link => new { link.DoctorId, link.ServiceId });
        builder.HasOne(link => link.Doctor).WithMany().HasForeignKey(link => link.DoctorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(link => link.Service).WithMany().HasForeignKey(link => link.ServiceId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(link => new { link.ServiceId, link.DoctorId });
    }
}
