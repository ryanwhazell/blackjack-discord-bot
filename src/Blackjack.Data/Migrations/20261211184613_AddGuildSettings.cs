using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Blackjack.Data.Migrations;

/// <inheritdoc />
public partial class _20261211184613_AddGuildSettings : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "GuildSettings",
            columns: table => new
            {
                GuildId = table.Column<ulong>(type: "INTEGER", nullable: false),
                LeaderboardChannelId = table.Column<ulong>(type: "INTEGER", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GuildSettings", x => x.GuildId);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "GuildSettings");
    }
}
