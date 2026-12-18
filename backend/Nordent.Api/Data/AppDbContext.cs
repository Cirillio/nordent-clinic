using Microsoft.EntityFrameworkCore;
using Nordent.Api.Data.Configurations;
using Nordent.Api.Entities;

namespace Nordent.Api.Data;

// Объединяет доступ к данным клиники через единую модель EF Core.
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<DoctorService> DoctorServices => Set<DoctorService>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<DoctorScheduleVersion> DoctorScheduleVersions => Set<DoctorScheduleVersion>();
    public DbSet<DoctorWeeklySchedule> DoctorWeeklySchedules => Set<DoctorWeeklySchedule>();
    public DbSet<DoctorScheduleException> DoctorScheduleExceptions => Set<DoctorScheduleException>();
    public DbSet<DoctorScheduleExceptionInterval> DoctorScheduleExceptionIntervals => Set<DoctorScheduleExceptionInterval>();

    // Подключает правила хранения сущностей к модели контекста.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfiguration(new ServiceConfiguration());
        modelBuilder.ApplyConfiguration(new DoctorConfiguration());
        modelBuilder.ApplyConfiguration(new DoctorServiceConfiguration());
        modelBuilder.ApplyConfiguration(new RoomConfiguration());
        modelBuilder.ApplyConfiguration(new DoctorScheduleVersionConfiguration());
        modelBuilder.ApplyConfiguration(new DoctorWeeklyScheduleConfiguration());
        modelBuilder.ApplyConfiguration(new DoctorScheduleExceptionConfiguration());
        modelBuilder.ApplyConfiguration(new DoctorScheduleExceptionIntervalConfiguration());
    }
}
