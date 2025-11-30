using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NCTPortal.Migrations
{
    /// <inheritdoc />
    public partial class AddJudgeFeedback : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "JudgeFeedbacks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    TeamId = table.Column<int>(type: "INTEGER", nullable: false),
                    Round = table.Column<string>(type: "TEXT", maxLength: 24, nullable: true),
                    JudgeUserId = table.Column<string>(type: "TEXT", nullable: false),
                    Title = table.Column<string>(type: "TEXT", maxLength: 120, nullable: true),
                    Comment = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JudgeFeedbacks", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_JudgeFeedbacks_TeamId_JudgeUserId_Round",
                table: "JudgeFeedbacks",
                columns: new[] { "TeamId", "JudgeUserId", "Round" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "JudgeFeedbacks");
        }
    }
}
