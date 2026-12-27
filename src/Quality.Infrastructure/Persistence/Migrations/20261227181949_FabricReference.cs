using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Quality.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FabricReference : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ReferencePhotos",
                table: "FabricLots",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferenceProfile",
                table: "FabricLots",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReferencedAt",
                table: "FabricLots",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_FabricLot_Reference",
                table: "FabricLots",
                sql: "num_nulls(\"ReferenceProfile\", \"ReferencePhotos\", \"ReferencedAt\") IN (0, 3)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_FabricLot_Reference",
                table: "FabricLots");

            migrationBuilder.DropColumn(
                name: "ReferencePhotos",
                table: "FabricLots");

            migrationBuilder.DropColumn(
                name: "ReferenceProfile",
                table: "FabricLots");

            migrationBuilder.DropColumn(
                name: "ReferencedAt",
                table: "FabricLots");
        }
    }
}
