using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EventBooking.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddTicketInventoryConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_TicketTypes_Price",
                table: "TicketTypes",
                sql: "[Price] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_TicketTypes_SoldQuantity",
                table: "TicketTypes",
                sql: "[SoldQuantity] >= 0 AND [SoldQuantity] <= [TotalQuantity]");

            migrationBuilder.AddCheckConstraint(
                name: "CK_TicketTypes_TotalQuantity",
                table: "TicketTypes",
                sql: "[TotalQuantity] > 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_TicketTypes_Price",
                table: "TicketTypes");

            migrationBuilder.DropCheckConstraint(
                name: "CK_TicketTypes_SoldQuantity",
                table: "TicketTypes");

            migrationBuilder.DropCheckConstraint(
                name: "CK_TicketTypes_TotalQuantity",
                table: "TicketTypes");
        }
    }
}
