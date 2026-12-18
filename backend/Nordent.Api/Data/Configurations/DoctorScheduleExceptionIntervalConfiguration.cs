using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nordent.Api.Entities;

namespace Nordent.Api.Data.Configurations;

// Задаёт хранение рабочих интервалов исключения с проверкой порядка часов и ссылкой на кабинет.
public sealed class DoctorScheduleExceptionIntervalConfiguration : IEntityTypeConfiguration<DoctorScheduleExceptionInterval>
{
    // Проверяет корректность интервала и запрещает удаление используемого кабинета.
    public void Configure(EntityTypeBuilder<DoctorScheduleExceptionInterval> builder)
    {
        builder.ToTable("DoctorScheduleExceptionIntervals", table => table.HasCheckConstraint(
            "CK_DoctorScheduleExceptionIntervals_TimeRange", "[EndLocalTime] > [StartLocalTime]"));
        builder.HasKey(interval => interval.Id);
        builder.Property(interval => interval.StartLocalTime).HasColumnType("time(0)");
        builder.Property(interval => interval.EndLocalTime).HasColumnType("time(0)");
        builder.HasOne(interval => interval.Exception)
            .WithMany(exception => exception.Intervals)
            .HasForeignKey(interval => interval.ExceptionId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(interval => interval.Room)
            .WithMany()
            .HasForeignKey(interval => interval.RoomId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(interval => new { interval.ExceptionId, interval.StartLocalTime });
        builder.HasIndex(interval => new { interval.RoomId, interval.StartLocalTime });
    }
}
