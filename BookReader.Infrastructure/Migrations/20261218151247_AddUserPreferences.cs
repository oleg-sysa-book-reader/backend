using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BookReader.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddUserPreferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "users",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "User");

            migrationBuilder.CreateTable(
                name: "user_preferences",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    PrimaryLanguage = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    LearningLanguage = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_preferences", x => x.UserId);
                    table.CheckConstraint("CK_UserPreferences_DifferentLanguages", "\"PrimaryLanguage\" <> \"LearningLanguage\"");
                    table.ForeignKey(
                        name: "FK_user_preferences_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql(
                """
                INSERT INTO user_preferences ("UserId", "PrimaryLanguage", "LearningLanguage")
                SELECT "Id", 'en', 'ua'
                FROM users
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM user_preferences
                    WHERE user_preferences."UserId" = users."Id"
                );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "user_preferences");

            migrationBuilder.DropColumn(
                name: "Name",
                table: "users");
        }
    }
}
