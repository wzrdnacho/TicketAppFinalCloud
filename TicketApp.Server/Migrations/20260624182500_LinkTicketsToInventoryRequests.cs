using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TicketApp.Server.Migrations
{
    /// <inheritdoc />
    public partial class LinkTicketsToInventoryRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TicketNumber1",
                table: "TicketPartRequests",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TicketPartRequests_TicketNumber1",
                table: "TicketPartRequests",
                column: "TicketNumber1");

            migrationBuilder.AddForeignKey(
                name: "FK_TicketPartRequests_Tickets_TicketNumber1",
                table: "TicketPartRequests",
                column: "TicketNumber1",
                principalTable: "Tickets",
                principalColumn: "TicketNumber");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TicketPartRequests_Tickets_TicketNumber1",
                table: "TicketPartRequests");

            migrationBuilder.DropIndex(
                name: "IX_TicketPartRequests_TicketNumber1",
                table: "TicketPartRequests");

            migrationBuilder.DropColumn(
                name: "TicketNumber1",
                table: "TicketPartRequests");
        }
    }
}
