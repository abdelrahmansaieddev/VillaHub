using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VillaHub.Domain.Entities;

namespace VillaHub.Infrastructure.Persistence.Configurations;

public class OtpCodeConfiguration : IEntityTypeConfiguration<OtpCode>
{
    public void Configure(EntityTypeBuilder<OtpCode> builder)
    {
        builder.ToTable("OtpCodes");

        builder.HasKey(o => o.Id);

        builder.Property(o => o.CodeHash).IsRequired().HasMaxLength(512);
        builder.Property(o => o.ExpiresAt).IsRequired();
        builder.Property(o => o.AttemptCount).IsRequired().HasDefaultValue(0);
        builder.Property(o => o.IsUsed).IsRequired().HasDefaultValue(false);

        builder.HasIndex(o => o.UserId);

        builder.HasOne(o => o.User)
            .WithMany(u => u.OtpCodes)
            .HasForeignKey(o => o.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
