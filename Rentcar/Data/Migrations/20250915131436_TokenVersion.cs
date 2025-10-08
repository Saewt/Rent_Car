using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rentcar.Data.Migrations
{
    /// <inheritdoc />
    public partial class TokenVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // PostgreSQL: Kolon zaten varsa eklemeye çalışma (idempotent)
            migrationBuilder.Sql("""
                                     ALTER TABLE "Users"
                                     ADD COLUMN IF NOT EXISTS "TokenVersion" integer NOT NULL DEFAULT 0;
                                 """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Geri alırken de varsa sil
            migrationBuilder.Sql("""
                                     ALTER TABLE "Users"
                                     DROP COLUMN IF EXISTS "TokenVersion";
                                 """);
        }
    }
}