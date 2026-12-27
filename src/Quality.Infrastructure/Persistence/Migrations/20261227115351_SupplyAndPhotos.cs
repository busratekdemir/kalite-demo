using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Quality.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SupplyAndPhotos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "ImageData",
                table: "ProductModels",
                type: "bytea",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ImageKey",
                table: "ProductModels",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SupplyRequests",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Number = table.Column<string>(type: "text", nullable: false),
                    Destination = table.Column<string>(type: "text", nullable: false),
                    ReceivedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    DueOn = table.Column<DateOnly>(type: "date", nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: false),
                    ProductModelId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplyRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SupplyRequests_ProductModels_ProductModelId",
                        column: x => x.ProductModelId,
                        principalTable: "ProductModels",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProductModels_ImageKey",
                table: "ProductModels",
                column: "ImageKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupplyRequests_Number",
                table: "SupplyRequests",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupplyRequests_ProductModelId",
                table: "SupplyRequests",
                column: "ProductModelId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SupplyRequests");

            migrationBuilder.DropIndex(
                name: "IX_ProductModels_ImageKey",
                table: "ProductModels");

            migrationBuilder.DropColumn(
                name: "ImageData",
                table: "ProductModels");

            migrationBuilder.DropColumn(
                name: "ImageKey",
                table: "ProductModels");
        }
    }
}
