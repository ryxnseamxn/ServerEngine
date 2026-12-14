using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace provisionerCore.Migrations
{
    /// <inheritdoc />
    public partial class NodePairing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AgentTokenHash",
                table: "Nodes",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OwnerSubject",
                table: "Nodes",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Relay_PortCount",
                table: "Nodes",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Relay_PortStart",
                table: "Nodes",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Relay_TunnelOctet",
                table: "Nodes",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Relay_WireGuardPublicKey",
                table: "Nodes",
                type: "character varying(44)",
                maxLength: 44,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "NodePairings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DeviceCodeHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    UserCode = table.Column<string>(type: "character varying(9)", maxLength: 9, nullable: false),
                    WireGuardPublicKey = table.Column<string>(type: "character varying(44)", maxLength: 44, nullable: false),
                    Hostname = table.Column<string>(type: "character varying(63)", maxLength: 63, nullable: false),
                    Cpus = table.Column<int>(type: "integer", nullable: false),
                    MemoryMB = table.Column<int>(type: "integer", nullable: false),
                    DiskMB = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    NodeId = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NodePairings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NodePairings_Nodes_NodeId",
                        column: x => x.NodeId,
                        principalTable: "Nodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Nodes_OwnerSubject",
                table: "Nodes",
                column: "OwnerSubject");

            migrationBuilder.CreateIndex(
                name: "IX_Nodes_Relay_PortStart",
                table: "Nodes",
                column: "Relay_PortStart",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Nodes_Relay_TunnelOctet",
                table: "Nodes",
                column: "Relay_TunnelOctet",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NodePairings_DeviceCodeHash",
                table: "NodePairings",
                column: "DeviceCodeHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NodePairings_NodeId",
                table: "NodePairings",
                column: "NodeId");

            migrationBuilder.CreateIndex(
                name: "IX_NodePairings_UserCode",
                table: "NodePairings",
                column: "UserCode",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NodePairings");

            migrationBuilder.DropIndex(
                name: "IX_Nodes_OwnerSubject",
                table: "Nodes");

            migrationBuilder.DropIndex(
                name: "IX_Nodes_Relay_PortStart",
                table: "Nodes");

            migrationBuilder.DropIndex(
                name: "IX_Nodes_Relay_TunnelOctet",
                table: "Nodes");

            migrationBuilder.DropColumn(
                name: "AgentTokenHash",
                table: "Nodes");

            migrationBuilder.DropColumn(
                name: "OwnerSubject",
                table: "Nodes");

            migrationBuilder.DropColumn(
                name: "Relay_PortCount",
                table: "Nodes");

            migrationBuilder.DropColumn(
                name: "Relay_PortStart",
                table: "Nodes");

            migrationBuilder.DropColumn(
                name: "Relay_TunnelOctet",
                table: "Nodes");

            migrationBuilder.DropColumn(
                name: "Relay_WireGuardPublicKey",
                table: "Nodes");
        }
    }
}
