using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations;

public partial class SelectOnlyMainMeaningByDefault : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            WITH ranked AS (
                SELECT "Id", ROW_NUMBER() OVER (
                    PARTITION BY "UserId", LOWER(TRIM("Word"))
                    ORDER BY "CreatedAt", "Id") AS meaning_number
                FROM "SavedCards"
            )
            UPDATE "SavedCards" AS cards
            SET "SelectedForStudy" = (ranked.meaning_number = 1)
            FROM ranked
            WHERE cards."Id" = ranked."Id";
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Selection choices are user data and cannot be safely reconstructed.
    }
}
