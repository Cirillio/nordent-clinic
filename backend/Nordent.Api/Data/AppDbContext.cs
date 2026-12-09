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
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingIdempotency> BookingIdempotencies => Set<BookingIdempotency>();

    // Подключает правила хранения сущностей к модели контекста.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfiguration(new ServiceConfiguration());
        modelBuilder.ApplyConfiguration(new DoctorConfiguration());
        modelBuilder.ApplyConfiguration(new DoctorServiceConfiguration());
        modelBuilder.ApplyConfiguration(new DoctorWorkIntervalConfiguration());
        modelBuilder.ApplyConfiguration(new BookingConfiguration());
        modelBuilder.ApplyConfiguration(new BookingIdempotencyConfiguration());
    }
}
