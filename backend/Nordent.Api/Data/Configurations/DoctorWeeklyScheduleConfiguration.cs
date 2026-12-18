using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nordent.Api.Entities;

namespace Nordent.Api.Data.Configurations;

// Задаёт хранение рабочих интервалов и назначений кабинетов внутри версии недельного графика.
public sealed class DoctorWeeklyScheduleConfiguration : IEntityTypeConfiguration<DoctorWeeklySchedule>
{
    // Проверяет день недели (1–7), порядок часов и целостность ссылок на версию и кабинет.
    public void Configure(EntityTypeBuilder<DoctorWeeklySchedule> builder)
    {
        builder.ToTable("DoctorWeeklySchedules", table =>
        {
            table.HasCheckConstraint("CK_DoctorWeeklySchedules_DayOfWeek", "[DayOfWeek] >= 1 AND [DayOfWeek] <= 7");
            table.HasCheckConstraint("CK_DoctorWeeklySchedules_TimeRange", "[EndLocalTime] > [StartLocalTime]");
        });
        builder.HasKey(interval => interval.Id);
        builder.Property(interval => interval.DayOfWeek).HasColumnType("tinyint");
        builder.Property(interval => interval.StartLocalTime).HasColumnType("time(0)");
        builder.Property(interval => interval.EndLocalTime).HasColumnType("time(0)");
        builder.HasOne(interval => interval.ScheduleVersion)
            .WithMany(version => version.WeeklySchedules)
            .HasForeignKey(interval => interval.ScheduleVersionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(interval => interval.Room)
            .WithMany()
            .HasForeignKey(interval => interval.RoomId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(interval => new { interval.ScheduleVersionId, interval.DayOfWeek, interval.StartLocalTime });
        builder.HasIndex(interval => new { interval.RoomId, interval.DayOfWeek, interval.StartLocalTime });
    }
}
