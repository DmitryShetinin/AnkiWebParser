using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAnkiSettingsToProfile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Anki_AutoCreateDeck",
                table: "Profiles",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "Anki_DeckName",
                table: "Profiles",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "Merriam Vocabulary");

            migrationBuilder.AddColumn<string>(
                name: "Anki_ModelName",
                table: "Profiles",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "MerriamWebsterBasic");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Anki_AutoCreateDeck",
                table: "Profiles");

            migrationBuilder.DropColumn(
                name: "Anki_DeckName",
                table: "Profiles");

            migrationBuilder.DropColumn(
                name: "Anki_ModelName",
                table: "Profiles");
        }
    }
}
