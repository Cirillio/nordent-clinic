using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nordent.Api.Entities;

namespace Nordent.Api.Data.Configurations;

public class BookingIdempotencyConfiguration : IEntityTypeConfiguration<BookingIdempotency>
{
    public void Configure(EntityTypeBuilder<BookingIdempotency> builder)
    {
        builder.ToTable("BookingIdempotencies", table => table.HasTrigger("TR_BookingIdempotencies_Immutable"));
        builder.HasKey(record => record.Key);
        builder.Property(record => record.Key).ValueGeneratedNever();
        builder.Property(record => record.RequestDigest).IsRequired().HasColumnType("binary(32)");
        builder.Property(record => record.OriginalStatus).IsRequired().HasMaxLength(32);
        builder.HasOne<Booking>().WithMany().HasForeignKey(record => record.BookingId).OnDelete(DeleteBehavior.Restrict);
    }
}
