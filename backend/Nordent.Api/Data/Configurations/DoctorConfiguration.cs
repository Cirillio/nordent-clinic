using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nordent.Api.Entities;

namespace Nordent.Api.Data.Configurations;

// Определяет хранение профилей врачей для публичного каталога.
public sealed class DoctorConfiguration : IEntityTypeConfiguration<Doctor>
{
    // Ограничивает обязательные поля профиля на уровне схемы.
    public void Configure(EntityTypeBuilder<Doctor> builder)
    {
        builder.ToTable("Doctors");
        builder.HasKey(doctor => doctor.Id);
        builder.Property(doctor => doctor.FullName).IsRequired().HasMaxLength(200);
        builder.Property(doctor => doctor.Specialty).IsRequired().HasMaxLength(200);
    }
}
