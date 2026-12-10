using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BolNews.Domain.Entities;
using BolNews.Domain.Entities.Base;// Ensure this using directive is present and correct
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;


namespace BolNews.Persistence.Context
{
    public class AppDbContext : IdentityDbContext<ApplicationUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<Article> Articles { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Author> Authors { get; set; }
        public DbSet<Reporter> Reporters { get; set; }
        public DbSet<ArticleAnalytics> ArticleAnalytics { get; set; }
        public DbSet<ArticleRevision> ArticleRevisions { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<ArticleDiscussionComment> ArticleDiscussionComments { get; set; }
        //public DbSet<AdPlacement> AdPlacements { get; set; }
        public DbSet<EditorialPlacement> EditorialPlacements { get; set; }
        public DbSet<Tag> Tags { get; set; }
        public DbSet<ArticleTag> ArticleTags { get; set; }
        public DbSet<FeaturedImageMetadata> FeaturedImageMetadata { get; set; }
        public DbSet<FeaturedImageTag> FeaturedImageTags { get; set; }
        public DbSet<MediaAsset> MediaAssets { get; set; }
        public DbSet<MediaAssetTag> MediaAssetTags { get; set; }
        public DbSet<BreakingNews> BreakingNews => Set<BreakingNews>();
        public DbSet<EditorialCategoryConfiguration> EditorialCategoryConfigurations { get; set; }
        public DbSet<ArticleInternalLinkRule> ArticleInternalLinkRules { get; set; }
        public DbSet<LiveEvent> LiveEvents { get; set; }
        public DbSet<LiveEventUpdate> LiveEventUpdates { get; set; }
        public DbSet<LiveEventArticle> LiveEventArticles { get; set; }
        public DbSet<LiveEventCandidate> LiveEventCandidates { get; set; }
        public DbSet<SiteSetting> SiteSettings { get; set; }
        public DbSet<UrlRedirect> UrlRedirects { get; set; }
        public DbSet<Poll> Polls { get; set; }
        public DbSet<PollOption> PollOptions { get; set; }
        public DbSet<PollVote> PollVotes { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<MediaAsset>()
                .Property(x => x.ContentHash)
                .HasMaxLength(64);

            modelBuilder.Entity<MediaAsset>()
                .HasIndex(x => new { x.MediaType, x.ContentHash })
                .IsUnique();

            modelBuilder.Entity<IdentityRole>(entity =>
            {
                entity.Property(x => x.Name).HasMaxLength(100);
                entity.Property(x => x.NormalizedName).HasMaxLength(100);
            });

            modelBuilder.Entity<ApplicationUser>(entity =>
            {
                entity.Property(x => x.NormalizedUserName).HasMaxLength(100);
                entity.Property(x => x.NormalizedEmail).HasMaxLength(100);
            });

            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

            modelBuilder.Entity<ArticleAnalytics>()
                .HasOne(a => a.Article)
                .WithMany()
                .HasForeignKey(a => a.ArticleId)
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired(false); // ✅ KEY FIX

            modelBuilder.Entity<ArticleDiscussionComment>(entity =>
            {
                entity.HasKey(x => x.Id);
                entity.HasIndex(x => x.ArticleId);

                entity.Property(x => x.Message)
                    .IsRequired()
                    .HasMaxLength(4000);

                entity.Property(x => x.UserId)
                    .IsRequired();

                entity.Property(x => x.CreatedAt)
                    .IsRequired();

                entity.HasQueryFilter(c => !c.Article.IsDeleted);

                entity.HasOne(x => x.Article)
                    .WithMany(x => x.DiscussionComments)
                    .HasForeignKey(x => x.ArticleId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(x => x.User)
                    .WithMany()
                    .HasForeignKey(x => x.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Soft delete filter
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                if (typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
                {
                    var method = typeof(AppDbContext)
                        .GetMethod(nameof(SetSoftDeleteFilter), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                        ?.MakeGenericMethod(entityType.ClrType);

                    method?.Invoke(null, new object[] { modelBuilder });
                }
            }
            // Author ↔ User (1:1)
            modelBuilder.Entity<Author>()
                .HasOne(a => a.User)
                .WithOne()
                .HasForeignKey<Author>(a => a.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Article ↔ Author (1:M)
            modelBuilder.Entity<Article>()
                .HasOne(a => a.Author)
                .WithMany(a => a.Articles)
                .HasForeignKey(a => a.AuthorId);

            modelBuilder.Entity<Article>()
                .HasOne(a => a.Reporter)
                .WithMany(r => r.Articles)
                .HasForeignKey(a => a.ReporterId)
                .OnDelete(DeleteBehavior.SetNull);

            //EditorialaCategoryConfiguration ↔ Category (1:M)
            modelBuilder.Entity<EditorialCategoryConfiguration>(entity =>
            {
                entity.ToTable("EditorialCategoryConfigurations");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.PlacementType)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(x => x.SortOrder)
                    .IsRequired();

                entity.Property(x => x.IsActive)
                    .IsRequired();

                entity.HasOne(x => x.Category)
                    .WithMany()
                    .HasForeignKey(x => x.CategoryId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(x => new
                {
                    x.PlacementType,
                    x.IsActive,
                    x.SortOrder
                })
                .HasDatabaseName("IX_ECC_Placement_Active_Order");

                entity.HasIndex(x => new
                {
                    x.PlacementType,
                    x.CategoryId
                })
                .IsUnique();
            });

        }
        

        private static void SetSoftDeleteFilter<T>(ModelBuilder modelBuilder)
            where T : BaseEntity
        {
            modelBuilder.Entity<T>().HasQueryFilter(e => !e.IsDeleted);
        }
    }
}
