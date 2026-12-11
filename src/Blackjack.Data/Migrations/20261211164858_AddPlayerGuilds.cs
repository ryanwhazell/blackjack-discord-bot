using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Blackjack.Data.Migrations;

/// <inheritdoc />
public partial class _20261211164858_AddPlayerGuilds : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "PlayerGuilds",
            columns: table => new
            {
                DiscordUserId = table.Column<ulong>(type: "INTEGER", nullable: false),
                GuildId = table.Column<ulong>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PlayerGuilds", x => new { x.DiscordUserId, x.GuildId });
                table.ForeignKey(
                    name: "FK_PlayerGuilds_Players_DiscordUserId",
                    column: x => x.DiscordUserId,
                    principalTable: "Players",
                    principalColumn: "DiscordUserId",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_PlayerGuilds_GuildId",
            table: "PlayerGuilds",
            column: "GuildId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "PlayerGuilds");
    }
}
