using BolNews.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BolNews.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261210000000_AddUrlRedirects")]
public partial class AddUrlRedirects : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "UrlRedirects",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                SourcePath = table.Column<string>(type: "varchar(700)", maxLength: 700, nullable: false).Annotation("MySql:CharSet", "utf8mb4"),
                SourcePathHash = table.Column<string>(type: "char(64)", unicode: true, fixedLength: true, maxLength: 64, nullable: false).Annotation("MySql:CharSet", "utf8mb4"),
                DestinationUrl = table.Column<string>(type: "varchar(2048)", maxLength: 2048, nullable: false).Annotation("MySql:CharSet", "utf8mb4"),
                IsPermanent = table.Column<bool>(type: "tinyint(1)", nullable: false),
                IsEnabled = table.Column<bool>(type: "tinyint(1)", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                CreatedBy = table.Column<string>(type: "varchar(450)", maxLength: 450, nullable: true).Annotation("MySql:CharSet", "utf8mb4"),
                UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                UpdatedBy = table.Column<string>(type: "varchar(450)", maxLength: 450, nullable: true).Annotation("MySql:CharSet", "utf8mb4"),
                IsDeleted = table.Column<bool>(type: "tinyint(1)", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_UrlRedirects", x => x.Id))
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.CreateIndex(name: "IX_UrlRedirects_SourcePathHash", table: "UrlRedirects", column: "SourcePathHash", unique: true);
        migrationBuilder.CreateIndex(name: "IX_UrlRedirects_IsEnabled", table: "UrlRedirects", column: "IsEnabled");
    }

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable(name: "UrlRedirects");
}
