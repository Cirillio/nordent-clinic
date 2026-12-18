using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nordent.Api.Entities;

namespace Nordent.Api.Data.Configurations;

// Гарантирует не более одного исключения на пару (врач, местная дата).
public sealed class DoctorScheduleExceptionConfiguration : IEntityTypeConfiguration<DoctorScheduleException>
{
    // Фиксирует уникальность даты у врача, ограничение причины и запрет удаления врача.
    public void Configure(EntityTypeBuilder<DoctorScheduleException> builder)
    {
        builder.ToTable("DoctorScheduleExceptions");
        builder.HasKey(exception => exception.Id);
        builder.Property(exception => exception.LocalDate).HasColumnType("date");
        builder.Property(exception => exception.Reason).HasMaxLength(500);
        builder.HasIndex(exception => new { exception.DoctorId, exception.LocalDate }).IsUnique();
        builder.HasOne(exception => exception.Doctor)
            .WithMany()
            .HasForeignKey(exception => exception.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
