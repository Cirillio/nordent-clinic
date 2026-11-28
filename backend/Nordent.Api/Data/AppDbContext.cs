using Microsoft.EntityFrameworkCore;
using Nordent.Api.Data.Configurations;
using Nordent.Api.Entities;

namespace Nordent.Api.Data;

// Объединяет доступ к данным клиники через единую модель EF Core.
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Service> Services => Set<Service>();

    // Подключает правила хранения сущностей к модели контекста.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfiguration(new ServiceConfiguration());
    }
}
