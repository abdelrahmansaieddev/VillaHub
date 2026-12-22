using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VillaHub.Domain.Entities;

namespace VillaHub.Infrastructure.Persistence.Configurations;

public class VillaConfiguration : IEntityTypeConfiguration<Villa>
{
    public void Configure(EntityTypeBuilder<Villa> builder)
    {
        builder.ToTable("Villas", t =>
            t.HasCheckConstraint("CK_Villas_PricePerNight", "[PricePerNight] > 0"));

        builder.HasKey(v => v.Id);

        builder.Property(v => v.Title).IsRequired().HasMaxLength(200);
        builder.Property(v => v.Description).IsRequired().HasMaxLength(2000);
        builder.Property(v => v.Address).IsRequired().HasMaxLength(500);
        builder.Property(v => v.City).IsRequired().HasMaxLength(100);
        builder.Property(v => v.PricePerNight).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(v => v.Bedrooms).IsRequired();
        builder.Property(v => v.Bathrooms).IsRequired();
        builder.Property(v => v.MaxGuests).IsRequired();
        builder.Property(v => v.IsActive).IsRequired().HasDefaultValue(true);

        builder.HasIndex(v => new { v.City, v.PricePerNight });

        builder.HasOne(v => v.Owner)
            .WithMany(u => u.Villas)
            .HasForeignKey(v => v.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
