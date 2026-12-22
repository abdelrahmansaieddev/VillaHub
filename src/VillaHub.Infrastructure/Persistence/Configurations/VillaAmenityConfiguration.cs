using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VillaHub.Domain.Entities;

namespace VillaHub.Infrastructure.Persistence.Configurations;

public class VillaAmenityConfiguration : IEntityTypeConfiguration<VillaAmenity>
{
    public void Configure(EntityTypeBuilder<VillaAmenity> builder)
    {
        builder.ToTable("VillaAmenities");

        builder.HasKey(va => va.Id);

        builder.HasIndex(va => new { va.VillaId, va.AmenityId }).IsUnique();

        builder.HasOne(va => va.Villa)
            .WithMany(v => v.VillaAmenities)
            .HasForeignKey(va => va.VillaId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(va => va.Amenity)
            .WithMany(a => a.VillaAmenities)
            .HasForeignKey(va => va.AmenityId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
