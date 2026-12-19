using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BookReader.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AIIntegrationUpdates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Translations_Search",
                table: "translations");

            migrationBuilder.AddColumn<string>(
                name: "AIModel",
                table: "translations",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "translations",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<int>(
                name: "PartOfSpeech",
                table: "translations",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "PromptVersion",
                table: "translations",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "word_examples",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TranslationId = table.Column<int>(type: "integer", nullable: false),
                    Sentence = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    TranslationValue = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_word_examples", x => x.Id);
                    table.ForeignKey(
                        name: "FK_word_examples_translations_TranslationId",
                        column: x => x.TranslationId,
                        principalTable: "translations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "word_synonyms",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TranslationId = table.Column<int>(type: "integer", nullable: false),
                    Source = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SynonymTranslation = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_word_synonyms", x => x.Id);
                    table.ForeignKey(
                        name: "FK_word_synonyms_translations_TranslationId",
                        column: x => x.TranslationId,
                        principalTable: "translations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Translations_Search",
                table: "translations",
                columns: new[] { "SourceLang", "TargetLang", "SourceWord", "PartOfSpeech" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_word_examples_TranslationId",
                table: "word_examples",
                column: "TranslationId");

            migrationBuilder.CreateIndex(
                name: "IX_word_synonyms_TranslationId",
                table: "word_synonyms",
                column: "TranslationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "word_examples");

            migrationBuilder.DropTable(
                name: "word_synonyms");

            migrationBuilder.DropIndex(
                name: "IX_Translations_Search",
                table: "translations");

            migrationBuilder.DropColumn(
                name: "AIModel",
                table: "translations");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "translations");

            migrationBuilder.DropColumn(
                name: "PartOfSpeech",
                table: "translations");

            migrationBuilder.DropColumn(
                name: "PromptVersion",
                table: "translations");

            migrationBuilder.CreateIndex(
                name: "IX_Translations_Search",
                table: "translations",
                columns: new[] { "SourceLang", "TargetLang", "SourceWord" },
                unique: true);
        }
    }
}
