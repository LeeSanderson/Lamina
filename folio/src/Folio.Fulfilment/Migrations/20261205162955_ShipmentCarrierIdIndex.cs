using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Folio.Fulfilment.Migrations
{
    /// <inheritdoc />
    public partial class ShipmentCarrierIdIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_shipments_carrier_shipment_id",
                table: "shipments",
                column: "carrier_shipment_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_shipments_carrier_shipment_id",
                table: "shipments");
        }
    }
}
