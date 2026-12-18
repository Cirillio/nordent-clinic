using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nordent.Api.Entities;

namespace Nordent.Api.Data.Configurations;

// Задаёт хранение версий недельного графика врача с полуоткрытым периодом [ValidFrom, ValidTo).
public sealed class DoctorScheduleVersionConfiguration : IEntityTypeConfiguration<DoctorScheduleVersion>
{
    // Проверяет корректность дат периода и запрещает удаление врача при наличии версий графика.
    public void Configure(EntityTypeBuilder<DoctorScheduleVersion> builder)
    {
        builder.ToTable("DoctorScheduleVersions", table => table.HasCheckConstraint(
            "CK_DoctorScheduleVersions_ValidPeriod", "[ValidTo] IS NULL OR [ValidTo] > [ValidFrom]"));
        builder.HasKey(version => version.Id);
        builder.Property(version => version.ValidFrom).HasColumnType("date");
        builder.Property(version => version.ValidTo).HasColumnType("date");
        builder.HasOne(version => version.Doctor)
            .WithMany()
            .HasForeignKey(version => version.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(version => new { version.DoctorId, version.ValidFrom });
    }
}
