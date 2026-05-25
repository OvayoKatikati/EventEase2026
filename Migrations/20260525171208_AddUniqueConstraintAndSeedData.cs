using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EventBookingPOE.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueConstraintAndSeedData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Bookings_VenueId",
                table: "Bookings");

            migrationBuilder.CreateIndex(
                name: "UQ_Booking_Venue_Date",
                table: "Bookings",
                columns: new[] { "VenueId", "BookingDate" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UQ_Booking_Venue_Date",
                table: "Bookings");

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_VenueId",
                table: "Bookings",
                column: "VenueId");
        }
    }
}
