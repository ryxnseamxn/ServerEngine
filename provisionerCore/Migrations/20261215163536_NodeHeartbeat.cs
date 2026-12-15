using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace provisionerCore.Migrations
{
    /// <inheritdoc />
    public partial class NodeHeartbeat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "NotBefore",
                table: "RentalJobs",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastSeenAt",
                table: "Nodes",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NotBefore",
                table: "RentalJobs");

            migrationBuilder.DropColumn(
                name: "LastSeenAt",
                table: "Nodes");
        }
    }
}
