using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nordent.Api.Entities;

namespace Nordent.Api.Data.Configurations;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("Bookings", table =>
        {
            table.HasCheckConstraint("CK_Bookings_TimeOrder", "[StartAtUtc] < [EndAtUtc]");
            table.HasCheckConstraint("CK_Bookings_Utc", "DATEPART(TZOFFSET, [StartAtUtc]) = 0 AND DATEPART(TZOFFSET, [EndAtUtc]) = 0");
            table.HasCheckConstraint("CK_Bookings_Status", "[Status] IN (2, 3)");
            table.HasTrigger("TR_Bookings_NoOverlap");
        });
        builder.HasKey(booking => booking.Id);
        builder.Property(booking => booking.PatientName).IsRequired().HasMaxLength(150);
        builder.Property(booking => booking.PatientPhone).IsRequired().HasMaxLength(32);
        builder.Property(booking => booking.Status).HasConversion<byte>();
        builder.HasOne<Doctor>().WithMany().HasForeignKey(booking => booking.DoctorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Service>().WithMany().HasForeignKey(booking => booking.ServiceId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(booking => new { booking.DoctorId, booking.StartAtUtc, booking.EndAtUtc });
    }
}
