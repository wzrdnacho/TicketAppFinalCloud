using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TicketApp.Server.Migrations
{
    /// <inheritdoc />
    public partial class AddTicketTypeFlags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "NeedsReview",
                table: "Tickets",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "SendToMaintenance",
                table: "Tickets",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NeedsReview",
                table: "Tickets");

            migrationBuilder.DropColumn(
                name: "SendToMaintenance",
                table: "Tickets");
        }
    }
}
