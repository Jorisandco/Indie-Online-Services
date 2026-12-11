using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Indie_Online_Services_Back_End.Database.Migrations
{
    /// <inheritdoc />
    public partial class uniqueusernames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_users_display_name",
                table: "users",
                column: "display_name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_users_display_name",
                table: "users");
        }
    }
}
