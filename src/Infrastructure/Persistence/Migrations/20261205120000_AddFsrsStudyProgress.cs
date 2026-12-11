using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations;

public partial class AddFsrsStudyProgress : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "SchedulerSettings",
            columns: table => new
            {
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                DesiredRetention = table.Column<double>(type: "double precision", nullable: false),
                EnableFuzzing = table.Column<bool>(type: "boolean", nullable: false),
                MaximumIntervalDays = table.Column<int>(type: "integer", nullable: false),
                LearningStepsJson = table.Column<string>(type: "jsonb", nullable: false),
                RelearningStepsJson = table.Column<string>(type: "jsonb", nullable: false),
                ParametersJson = table.Column<string>(type: "jsonb", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SchedulerSettings", x => x.UserId);
                table.ForeignKey("FK_SchedulerSettings_Users_UserId", x => x.UserId,
                    principalTable: "Users", principalColumn: "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "CardProgress",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                CardId = table.Column<Guid>(type: "uuid", nullable: false),
                State = table.Column<int>(type: "integer", nullable: false),
                Step = table.Column<int>(type: "integer", nullable: true),
                Stability = table.Column<double>(type: "double precision", nullable: true),
                Difficulty = table.Column<double>(type: "double precision", nullable: true),
                Due = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                LastReview = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                Version = table.Column<int>(type: "integer", nullable: false, defaultValue: 0)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CardProgress", x => x.Id);
                table.ForeignKey("FK_CardProgress_Users_UserId", x => x.UserId,
                    principalTable: "Users", principalColumn: "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_CardProgress_SavedCards_CardId_UserId", x => new { x.CardId, x.UserId },
                    principalTable: "SavedCards", principalColumns: new[] { "Id", "UserId" }, onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "CardReviewHistory",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                CardId = table.Column<Guid>(type: "uuid", nullable: false),
                Rating = table.Column<int>(type: "integer", nullable: false),
                ReviewDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ReviewDurationMs = table.Column<long>(type: "bigint", nullable: true),
                StabilityBefore = table.Column<double>(type: "double precision", nullable: true),
                StabilityAfter = table.Column<double>(type: "double precision", nullable: true),
                DifficultyBefore = table.Column<double>(type: "double precision", nullable: true),
                DifficultyAfter = table.Column<double>(type: "double precision", nullable: true),
                StateBefore = table.Column<int>(type: "integer", nullable: false),
                StateAfter = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CardReviewHistory", x => x.Id);
                table.ForeignKey("FK_CardReviewHistory_Users_UserId", x => x.UserId,
                    principalTable: "Users", principalColumn: "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_CardReviewHistory_SavedCards_CardId_UserId", x => new { x.CardId, x.UserId },
                    principalTable: "SavedCards", principalColumns: new[] { "Id", "UserId" }, onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(name: "IX_CardProgress_UserId_CardId", table: "CardProgress", columns: new[] { "UserId", "CardId" }, unique: true);
        migrationBuilder.CreateIndex(name: "IX_CardProgress_UserId_Due", table: "CardProgress", columns: new[] { "UserId", "Due" });
        migrationBuilder.CreateIndex(name: "IX_CardProgress_CardId_UserId", table: "CardProgress", columns: new[] { "CardId", "UserId" }, unique: true);
        migrationBuilder.CreateIndex(name: "IX_CardReviewHistory_UserId_CardId_ReviewDate", table: "CardReviewHistory", columns: new[] { "UserId", "CardId", "ReviewDate" });
        migrationBuilder.CreateIndex(name: "IX_CardReviewHistory_CardId_UserId", table: "CardReviewHistory", columns: new[] { "CardId", "UserId" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "CardReviewHistory");
        migrationBuilder.DropTable(name: "CardProgress");
        migrationBuilder.DropTable(name: "SchedulerSettings");
    }
}
