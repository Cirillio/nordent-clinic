using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nordent.Api.Entities;

namespace Nordent.Api.Data.Configurations;

// Закрепляет правила хранения услуг на уровне базы данных.
public class ServiceConfiguration : IEntityTypeConfiguration<Service>
{
    // Защищает каталог от некорректной цены и длительности независимо от способа записи.
    public void Configure(EntityTypeBuilder<Service> builder)
    {
        builder.ToTable("Services", table =>
        {
            table.HasCheckConstraint("CK_Services_Price", "[Price] >= 0");
            table.HasCheckConstraint(
                "CK_Services_DurationMinutes",
                "[DurationMinutes] > 0 AND [DurationMinutes] % 15 = 0");
        });
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Name).IsRequired().HasMaxLength(200);
        builder.Property(b => b.Price).HasPrecision(10, 2);
    }
}
