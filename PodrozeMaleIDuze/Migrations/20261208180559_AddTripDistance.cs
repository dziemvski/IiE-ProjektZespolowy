using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PodrozeMaleIDuze.Migrations
{
    /// <inheritdoc />
    public partial class AddTripDistance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "DistanceKm",
                table: "Trips",
                type: "double precision",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DistanceKm",
                table: "Trips");
        }
    }
}
