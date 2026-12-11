using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace provisionerCore.Migrations
{
    /// <inheritdoc />
    public partial class RentalEulaAcceptedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "EulaAcceptedAt",
                table: "Rentals",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EulaAcceptedAt",
                table: "Rentals");
        }
    }
}
