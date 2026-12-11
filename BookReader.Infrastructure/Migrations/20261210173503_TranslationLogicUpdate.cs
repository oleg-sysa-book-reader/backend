using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BookReader.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class TranslationLogicUpdate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AIModel",
                table: "translations");

            migrationBuilder.RenameColumn(
                name: "PromptVersion",
                table: "translations",
                newName: "WordTranslation");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "WordTranslation",
                table: "translations",
                newName: "PromptVersion");

            migrationBuilder.AddColumn<string>(
                name: "AIModel",
                table: "translations",
                type: "text",
                nullable: false,
                defaultValue: "");
        }
    }
}
