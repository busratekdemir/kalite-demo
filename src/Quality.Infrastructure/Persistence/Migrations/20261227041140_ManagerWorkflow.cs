using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Quality.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ManagerWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "StartOn",
                table: "WorkOrders",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "State",
                table: "WorkOrders",
                type: "text",
                nullable: false,
                defaultValue: "Bekliyor");

            migrationBuilder.AddColumn<string>(
                name: "StateReason",
                table: "WorkOrders",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Color",
                table: "ProductModels",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Fabric",
                table: "ProductModels",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Fit",
                table: "ProductModels",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Photo",
                table: "ProductModels",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "State",
                table: "Employees",
                type: "text",
                nullable: false,
                defaultValue: "Bekliyor");

            migrationBuilder.AddColumn<string>(
                name: "StateReason",
                table: "Employees",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "StartOn",
                table: "WorkOrders");

            migrationBuilder.DropColumn(
                name: "State",
                table: "WorkOrders");

            migrationBuilder.DropColumn(
                name: "StateReason",
                table: "WorkOrders");

            migrationBuilder.DropColumn(
                name: "Color",
                table: "ProductModels");

            migrationBuilder.DropColumn(
                name: "Fabric",
                table: "ProductModels");

            migrationBuilder.DropColumn(
                name: "Fit",
                table: "ProductModels");

            migrationBuilder.DropColumn(
                name: "Photo",
                table: "ProductModels");

            migrationBuilder.DropColumn(
                name: "State",
                table: "Employees");

            migrationBuilder.DropColumn(
                name: "StateReason",
                table: "Employees");
        }
    }
}
