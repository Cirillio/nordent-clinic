using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nordent.Api.Entities;

namespace Nordent.Api.Data.Configurations;

// Определяет хранение кабинетов для будущего расписания врачей.
public sealed class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    // Обеспечивает идентификацию кабинета и наличие его названия.
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.ToTable("Rooms");
        builder.HasKey(room => room.Id);
        builder.Property(room => room.Name).IsRequired().HasMaxLength(200);
    }
}
