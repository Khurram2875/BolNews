using BolNews.Persistence.Context;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BolNews.Persistence.Migrations;

/// <summary>
/// Covering index for the Dashboard's date-range analytics queries (ArticleAnalytics holds millions of rows).
/// Skips creation when the index already exists (it may have been added by hand on a staging copy).
/// </summary>
[DbContext(typeof(AppDbContext))]
[Migration("20261213000000_AddArticleAnalyticsDateIndex")]
public partial class AddArticleAnalyticsDateIndex : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
SET @ix := (SELECT COUNT(*) FROM information_schema.statistics WHERE table_schema = DATABASE() AND table_name = 'ArticleAnalytics' AND index_name = 'IX_ArticleAnalytics_Date_ArticleId_Cover');
SET @sql := IF(@ix = 0, 'CREATE INDEX `IX_ArticleAnalytics_Date_ArticleId_Cover` ON `ArticleAnalytics` (`Date`, `ArticleId`, `Impressions`, `Clicks`)', 'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
SET @ix := (SELECT COUNT(*) FROM information_schema.statistics WHERE table_schema = DATABASE() AND table_name = 'ArticleAnalytics' AND index_name = 'IX_ArticleAnalytics_Date_ArticleId_Cover');
SET @sql := IF(@ix > 0, 'DROP INDEX `IX_ArticleAnalytics_Date_ArticleId_Cover` ON `ArticleAnalytics`', 'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;");
    }
}
