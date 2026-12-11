using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BookReader.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateTranslationStructure : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_word_examples_translations_TranslationId",
                table: "word_examples");

            migrationBuilder.DropForeignKey(
                name: "FK_word_synonyms_translations_TranslationId",
                table: "word_synonyms");

            migrationBuilder.DropIndex(
                name: "IX_Translations_Search",
                table: "translations");

            migrationBuilder.DropColumn(
                name: "PartOfSpeech",
                table: "translations");

            migrationBuilder.DropColumn(
                name: "TranslatedWord",
                table: "translations");

            migrationBuilder.RenameColumn(
                name: "TranslationId",
                table: "word_synonyms",
                newName: "WordMeaningId");

            migrationBuilder.RenameIndex(
                name: "IX_word_synonyms_TranslationId",
                table: "word_synonyms",
                newName: "IX_word_synonyms_WordMeaningId");

            migrationBuilder.RenameColumn(
                name: "TranslationId",
                table: "word_examples",
                newName: "WordMeaningId");

            migrationBuilder.RenameIndex(
                name: "IX_word_examples_TranslationId",
                table: "word_examples",
                newName: "IX_word_examples_WordMeaningId");

            migrationBuilder.AddColumn<int>(
                name: "MeaningId",
                table: "word_synonyms",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "word_meanings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TranslationId = table.Column<int>(type: "integer", nullable: false),
                    WordTranslation = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    PartOfSpeech = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_word_meanings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_word_meanings_translations_TranslationId",
                        column: x => x.TranslationId,
                        principalTable: "translations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_word_synonyms_MeaningId",
                table: "word_synonyms",
                column: "MeaningId");

            migrationBuilder.CreateIndex(
                name: "IX_Translations_Search",
                table: "translations",
                columns: new[] { "SourceLang", "TargetLang", "SourceWord" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_word_meanings_TranslationId",
                table: "word_meanings",
                column: "TranslationId");

            migrationBuilder.AddForeignKey(
                name: "FK_word_examples_word_meanings_WordMeaningId",
                table: "word_examples",
                column: "WordMeaningId",
                principalTable: "word_meanings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_word_synonyms_word_meanings_MeaningId",
                table: "word_synonyms",
                column: "MeaningId",
                principalTable: "word_meanings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_word_synonyms_word_meanings_WordMeaningId",
                table: "word_synonyms",
                column: "WordMeaningId",
                principalTable: "word_meanings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_word_examples_word_meanings_WordMeaningId",
                table: "word_examples");

            migrationBuilder.DropForeignKey(
                name: "FK_word_synonyms_word_meanings_MeaningId",
                table: "word_synonyms");

            migrationBuilder.DropForeignKey(
                name: "FK_word_synonyms_word_meanings_WordMeaningId",
                table: "word_synonyms");

            migrationBuilder.DropTable(
                name: "word_meanings");

            migrationBuilder.DropIndex(
                name: "IX_word_synonyms_MeaningId",
                table: "word_synonyms");

            migrationBuilder.DropIndex(
                name: "IX_Translations_Search",
                table: "translations");

            migrationBuilder.DropColumn(
                name: "MeaningId",
                table: "word_synonyms");

            migrationBuilder.RenameColumn(
                name: "WordMeaningId",
                table: "word_synonyms",
                newName: "TranslationId");

            migrationBuilder.RenameIndex(
                name: "IX_word_synonyms_WordMeaningId",
                table: "word_synonyms",
                newName: "IX_word_synonyms_TranslationId");

            migrationBuilder.RenameColumn(
                name: "WordMeaningId",
                table: "word_examples",
                newName: "TranslationId");

            migrationBuilder.RenameIndex(
                name: "IX_word_examples_WordMeaningId",
                table: "word_examples",
                newName: "IX_word_examples_TranslationId");

            migrationBuilder.AddColumn<int>(
                name: "PartOfSpeech",
                table: "translations",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "TranslatedWord",
                table: "translations",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Translations_Search",
                table: "translations",
                columns: new[] { "SourceLang", "TargetLang", "SourceWord", "PartOfSpeech" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_word_examples_translations_TranslationId",
                table: "word_examples",
                column: "TranslationId",
                principalTable: "translations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_word_synonyms_translations_TranslationId",
                table: "word_synonyms",
                column: "TranslationId",
                principalTable: "translations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
