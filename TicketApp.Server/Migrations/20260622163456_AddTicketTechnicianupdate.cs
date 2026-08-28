using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TicketApp.Server.Migrations
{
    /// <inheritdoc />
    public partial class AddTicketTechnicianupdate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TicketTechnicians",
                columns: table => new
                {
                    TicketNumber = table.Column<int>(type: "integer", nullable: false),
                    TechnicianID = table.Column<long>(type: "bigint", nullable: false),
                    TechOrder = table.Column<int>(type: "integer", nullable: false),
                    Role = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TicketTechnicians", x => new { x.TicketNumber, x.TechnicianID });
                    table.ForeignKey(
                        name: "FK_TicketTechnicians_Technicians_TechnicianID",
                        column: x => x.TechnicianID,
                        principalTable: "Technicians",
                        principalColumn: "TechnicianID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TicketTechnicians_Tickets_TicketNumber",
                        column: x => x.TicketNumber,
                        principalTable: "Tickets",
                        principalColumn: "TicketNumber",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TicketTechnicians_TechnicianID",
                table: "TicketTechnicians",
                column: "TechnicianID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TicketTechnicians");
        }
    }
}
