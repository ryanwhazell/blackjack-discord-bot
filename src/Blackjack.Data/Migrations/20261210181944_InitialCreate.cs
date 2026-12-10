using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Blackjack.Data.Migrations;

/// <inheritdoc />
public partial class _20261210181944_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Players",
            columns: table => new
            {
                DiscordUserId = table.Column<ulong>(type: "INTEGER", nullable: false),
                Balance = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Players", x => x.DiscordUserId);
                table.CheckConstraint("CK_Players_Balance_NotNegative", "\"Balance\" >= 0");
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Players");
    }
}
