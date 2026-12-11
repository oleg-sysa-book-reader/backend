using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BookReader.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FixWordSynonymRelationship : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_word_synonyms_word_meanings_MeaningId",
                table: "word_synonyms");

            migrationBuilder.DropIndex(
                name: "IX_word_synonyms_MeaningId",
                table: "word_synonyms");

            migrationBuilder.DropColumn(
                name: "MeaningId",
                table: "word_synonyms");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MeaningId",
                table: "word_synonyms",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_word_synonyms_MeaningId",
                table: "word_synonyms",
                column: "MeaningId");

            migrationBuilder.AddForeignKey(
                name: "FK_word_synonyms_word_meanings_MeaningId",
                table: "word_synonyms",
                column: "MeaningId",
                principalTable: "word_meanings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
