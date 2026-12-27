using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Quality.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProductionPlanning : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CustomerName",
                table: "WorkOrders",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateOnly>(
                name: "DueOn",
                table: "WorkOrders",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<bool>(
                name: "IsPriority",
                table: "WorkOrders",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "OrderNumber",
                table: "WorkOrders",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "ReceivedOn",
                table: "WorkOrders",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<int>(
                name: "MinutesPerSet",
                table: "ProductModels",
                type: "integer",
                nullable: false,
                defaultValue: 8);

            migrationBuilder.CreateTable(
                name: "Plans",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    StartDay = table.Column<DateOnly>(type: "date", nullable: false),
                    Schedule = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Plans", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrders_DueOn",
                table: "WorkOrders",
                column: "DueOn");

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrders_OrderNumber",
                table: "WorkOrders",
                column: "OrderNumber",
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_WorkOrder_Dates",
                table: "WorkOrders",
                sql: "\"DueOn\" >= \"ReceivedOn\"");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Product_Duration",
                table: "ProductModels",
                sql: "\"MinutesPerSet\" BETWEEN 1 AND 420");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Plans");

            migrationBuilder.DropIndex(
                name: "IX_WorkOrders_DueOn",
                table: "WorkOrders");

            migrationBuilder.DropIndex(
                name: "IX_WorkOrders_OrderNumber",
                table: "WorkOrders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_WorkOrder_Dates",
                table: "WorkOrders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Product_Duration",
                table: "ProductModels");

            migrationBuilder.DropColumn(
                name: "CustomerName",
                table: "WorkOrders");

            migrationBuilder.DropColumn(
                name: "DueOn",
                table: "WorkOrders");

            migrationBuilder.DropColumn(
                name: "IsPriority",
                table: "WorkOrders");

            migrationBuilder.DropColumn(
                name: "OrderNumber",
                table: "WorkOrders");

            migrationBuilder.DropColumn(
                name: "ReceivedOn",
                table: "WorkOrders");

            migrationBuilder.DropColumn(
                name: "MinutesPerSet",
                table: "ProductModels");
        }
    }
}
