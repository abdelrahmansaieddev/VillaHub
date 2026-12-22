using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VillaHub.Domain.Entities;

namespace VillaHub.Infrastructure.Persistence.Configurations;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("Bookings", t =>
            t.HasCheckConstraint("CK_Bookings_TotalPrice", "[TotalPrice] >= 0"));

        builder.HasKey(b => b.Id);

        builder.Property(b => b.CheckIn).IsRequired();
        builder.Property(b => b.CheckOut).IsRequired();
        builder.Property(b => b.TotalPrice).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(b => b.Status).HasConversion<string>().IsRequired().HasMaxLength(20);
        builder.Property(b => b.GuestCount).IsRequired();

        builder.HasIndex(b => new { b.VillaId, b.CheckIn, b.CheckOut });

        builder.HasOne(b => b.Villa)
            .WithMany(v => v.Bookings)
            .HasForeignKey(b => b.VillaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.Customer)
            .WithMany(u => u.Bookings)
            .HasForeignKey(b => b.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
