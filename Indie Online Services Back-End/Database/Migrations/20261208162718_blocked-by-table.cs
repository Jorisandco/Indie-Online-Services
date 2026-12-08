using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Indie_Online_Services_Back_End.Database.Migrations
{
    /// <inheritdoc />
    public partial class blockedbytable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "has_blocked",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    BlockedId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_has_blocked", x => new { x.UserId, x.BlockedId });
                    table.CheckConstraint("CK_Blocked_NotSelf", "\"RequesterId\" <> \"AddresseeId\"");
                    table.ForeignKey(
                        name: "FK_has_blocked_users_BlockedId",
                        column: x => x.BlockedId,
                        principalTable: "users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_has_blocked_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_has_blocked_BlockedId_UserId",
                table: "has_blocked",
                columns: new[] { "BlockedId", "UserId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "has_blocked");
        }
    }
}
