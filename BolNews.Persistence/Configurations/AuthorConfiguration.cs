using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BolNews.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BolNews.Persistence.Configurations
{
    public class AuthorConfiguration : IEntityTypeConfiguration<Author>
    {
        public void Configure(EntityTypeBuilder<Author> builder)
        {
            builder.ToTable("Authors");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(x => x.Bio)
                .HasMaxLength(2000);

            builder.Property(x => x.JobTitle).HasMaxLength(120);
            builder.Property(x => x.FacebookUrl).HasMaxLength(500);
            builder.Property(x => x.InstagramUrl).HasMaxLength(500);
            builder.Property(x => x.XUrl).HasMaxLength(500);
            builder.Property(x => x.LinkedInUrl).HasMaxLength(500);
        }
    }
}
