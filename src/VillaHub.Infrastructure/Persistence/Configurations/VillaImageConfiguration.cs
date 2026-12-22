using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VillaHub.Domain.Entities;

namespace VillaHub.Infrastructure.Persistence.Configurations;

public class VillaImageConfiguration : IEntityTypeConfiguration<VillaImage>
{
    public void Configure(EntityTypeBuilder<VillaImage> builder)
    {
        builder.ToTable("VillaImages");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.ImageUrl).IsRequired().HasMaxLength(500);
        builder.Property(i => i.IsCover).IsRequired().HasDefaultValue(false);
        builder.Property(i => i.SortOrder).IsRequired().HasDefaultValue(0);

        builder.HasIndex(i => i.VillaId);

        builder.HasOne(i => i.Villa)
            .WithMany(v => v.Images)
            .HasForeignKey(i => i.VillaId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
