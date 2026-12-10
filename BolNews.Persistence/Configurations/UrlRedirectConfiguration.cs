using BolNews.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BolNews.Persistence.Configurations;

public class UrlRedirectConfiguration : IEntityTypeConfiguration<UrlRedirect>
{
    public void Configure(EntityTypeBuilder<UrlRedirect> builder)
    {
        builder.ToTable("UrlRedirects");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.SourcePath).IsRequired().HasMaxLength(700);
        builder.Property(x => x.SourcePathHash).IsRequired().HasMaxLength(64).HasColumnType("char(64)");
        builder.Property(x => x.DestinationUrl).IsRequired().HasMaxLength(2048);
        builder.Property(x => x.CreatedBy).HasMaxLength(450);
        builder.Property(x => x.UpdatedBy).HasMaxLength(450);
        builder.HasIndex(x => x.SourcePathHash).IsUnique();
        builder.HasIndex(x => x.IsEnabled);
    }
}
