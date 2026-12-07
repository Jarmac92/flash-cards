using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlashCards.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ProgressId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_Progress",
                table: "Progress");

            migrationBuilder.AddColumn<Guid>(
                name: "Id",
                table: "Progress",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddPrimaryKey(
                name: "PK_Progress",
                table: "Progress",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_Progress_CardId_DeckId_DeckListId",
                table: "Progress",
                columns: new[] { "CardId", "DeckId", "DeckListId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_Progress",
                table: "Progress");

            migrationBuilder.DropIndex(
                name: "IX_Progress_CardId_DeckId_DeckListId",
                table: "Progress");

            migrationBuilder.DropColumn(
                name: "Id",
                table: "Progress");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Progress",
                table: "Progress",
                columns: new[] { "CardId", "DeckId", "DeckListId" });
        }
    }
}
