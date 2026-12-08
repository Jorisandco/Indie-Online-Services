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
            migrationBuilder.DropCheckConstraint(
                name: "CK_Blocked_NotSelf",
                table: "has_blocked");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Blocked_NotSelf",
                table: "has_blocked",
                sql: "\"BlockedId\" <> \"UserId\"");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Blocked_NotSelf",
                table: "has_blocked");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Blocked_NotSelf",
                table: "has_blocked",
                sql: "\"RequesterId\" <> \"AddresseeId\"");
        }
    }
}
