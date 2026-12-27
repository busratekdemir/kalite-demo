using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Quality.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialQuality : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DefectTypes",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DefectTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Employees",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "text", nullable: false),
                    DisplayName = table.Column<string>(type: "text", nullable: false),
                    JobTitle = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Employees", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FabricLots",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FabricLots", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Machines",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "text", nullable: false),
                    Type = table.Column<string>(type: "text", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Machines", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProductionLines",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionLines", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProductModels",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductModels", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Shifts",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "text", nullable: false),
                    StartsAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndsAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Shifts", x => x.Id);
                    table.CheckConstraint("CK_Shift_Time", "\"EndsAt\" > \"StartsAt\"");
                });

            migrationBuilder.CreateTable(
                name: "WorkOrders",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "text", nullable: false),
                    PlannedQuantity = table.Column<int>(type: "integer", nullable: false),
                    InspectionArea = table.Column<string>(type: "text", nullable: false),
                    ProductModelId = table.Column<long>(type: "bigint", nullable: false),
                    FabricLotId = table.Column<long>(type: "bigint", nullable: false),
                    ProductionLineId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkOrders", x => x.Id);
                    table.CheckConstraint("CK_WorkOrder_Quantity", "\"PlannedQuantity\" > 0");
                    table.ForeignKey(
                        name: "FK_WorkOrders_FabricLots_FabricLotId",
                        column: x => x.FabricLotId,
                        principalTable: "FabricLots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkOrders_ProductModels_ProductModelId",
                        column: x => x.ProductModelId,
                        principalTable: "ProductModels",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkOrders_ProductionLines_ProductionLineId",
                        column: x => x.ProductionLineId,
                        principalTable: "ProductionLines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Assignments",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProductionLineId = table.Column<long>(type: "bigint", nullable: false),
                    MachineId = table.Column<long>(type: "bigint", nullable: false),
                    EmployeeId = table.Column<long>(type: "bigint", nullable: false),
                    ShiftId = table.Column<long>(type: "bigint", nullable: false),
                    StartsAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndsAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Assignments", x => x.Id);
                    table.CheckConstraint("CK_Assignment_Time", "\"EndsAt\" > \"StartsAt\"");
                    table.ForeignKey(
                        name: "FK_Assignments_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Assignments_Machines_MachineId",
                        column: x => x.MachineId,
                        principalTable: "Machines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Assignments_ProductionLines_ProductionLineId",
                        column: x => x.ProductionLineId,
                        principalTable: "ProductionLines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Assignments_Shifts_ShiftId",
                        column: x => x.ShiftId,
                        principalTable: "Shifts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductionUnits",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SerialNumber = table.Column<string>(type: "text", nullable: false),
                    ProducedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    WorkOrderId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionUnits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductionUnits_WorkOrders_WorkOrderId",
                        column: x => x.WorkOrderId,
                        principalTable: "WorkOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OperationRuns",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProductionUnitId = table.Column<long>(type: "bigint", nullable: false),
                    AssignmentId = table.Column<long>(type: "bigint", nullable: false),
                    OperationType = table.Column<string>(type: "text", nullable: false),
                    PerformedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OperationRuns", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OperationRuns_Assignments_AssignmentId",
                        column: x => x.AssignmentId,
                        principalTable: "Assignments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OperationRuns_ProductionUnits_ProductionUnitId",
                        column: x => x.ProductionUnitId,
                        principalTable: "ProductionUnits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AnalysisJobs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    InspectionId = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    Attempts = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnalysisJobs", x => x.Id);
                    table.CheckConstraint("CK_AnalysisJob_Status", "\"Attempts\" >= 0 AND \"Status\" IN ('Pending', 'Processing', 'Completed', 'Failed')");
                });

            migrationBuilder.CreateTable(
                name: "Predictions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AnalysisJobId = table.Column<long>(type: "bigint", nullable: false),
                    ModelVersion = table.Column<string>(type: "text", nullable: false),
                    Score = table.Column<double>(type: "double precision", nullable: false),
                    Threshold = table.Column<double>(type: "double precision", nullable: false),
                    RegionsJson = table.Column<string>(type: "jsonb", nullable: false),
                    InferenceMs = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Predictions", x => x.Id);
                    table.CheckConstraint("CK_Prediction_Result", "\"InferenceMs\" >= 0 AND jsonb_typeof(\"RegionsJson\") = 'array'");
                    table.ForeignKey(
                        name: "FK_Predictions_AnalysisJobs_AnalysisJobId",
                        column: x => x.AnalysisJobId,
                        principalTable: "AnalysisJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AuditEvents",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    InspectionId = table.Column<long>(type: "bigint", nullable: false),
                    ActorKey = table.Column<string>(type: "text", nullable: false),
                    Action = table.Column<string>(type: "text", nullable: false),
                    OccurredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditEvents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ConfirmedDefects",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ReviewId = table.Column<long>(type: "bigint", nullable: false),
                    DefectTypeId = table.Column<long>(type: "bigint", nullable: false),
                    Note = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfirmedDefects", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ConfirmedDefects_DefectTypes_DefectTypeId",
                        column: x => x.DefectTypeId,
                        principalTable: "DefectTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Inspections",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    OperationRunId = table.Column<long>(type: "bigint", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    InspectedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Area = table.Column<string>(type: "text", nullable: false),
                    ImageKey = table.Column<string>(type: "text", nullable: true),
                    PreviousReworkId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Inspections", x => x.Id);
                    table.CheckConstraint("CK_Inspection_Sequence", "(\"Sequence\" = 1 AND \"PreviousReworkId\" IS NULL)\nOR (\"Sequence\" > 1 AND \"PreviousReworkId\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_Inspections_OperationRuns_OperationRunId",
                        column: x => x.OperationRunId,
                        principalTable: "OperationRuns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Reviews",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    InspectionId = table.Column<long>(type: "bigint", nullable: false),
                    PredictionId = table.Column<long>(type: "bigint", nullable: true),
                    ReviewerKey = table.Column<string>(type: "text", nullable: false),
                    Decision = table.Column<string>(type: "text", nullable: false),
                    ReviewedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Reason = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reviews", x => x.Id);
                    table.CheckConstraint("CK_Review_Decision", "\"Decision\" = 'Accept' OR\n(\"Decision\" IN ('Rework', 'Hold') AND length(trim(coalesce(\"Reason\", ''))) > 0)");
                    table.ForeignKey(
                        name: "FK_Reviews_Inspections_InspectionId",
                        column: x => x.InspectionId,
                        principalTable: "Inspections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Reviews_Predictions_PredictionId",
                        column: x => x.PredictionId,
                        principalTable: "Predictions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Reworks",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ReviewId = table.Column<long>(type: "bigint", nullable: false),
                    OpenedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ActionTaken = table.Column<string>(type: "text", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reworks", x => x.Id);
                    table.CheckConstraint("CK_Rework_Time", "\"CompletedAt\" IS NULL OR (\"CompletedAt\" >= \"OpenedAt\" AND length(trim(coalesce(\"ActionTaken\", ''))) > 0)");
                    table.ForeignKey(
                        name: "FK_Reworks_Reviews_ReviewId",
                        column: x => x.ReviewId,
                        principalTable: "Reviews",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AnalysisJobs_InspectionId",
                table: "AnalysisJobs",
                column: "InspectionId");

            migrationBuilder.CreateIndex(
                name: "IX_AnalysisJobs_RequestId",
                table: "AnalysisJobs",
                column: "RequestId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AnalysisJobs_Status_CreatedAt",
                table: "AnalysisJobs",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_EmployeeId",
                table: "Assignments",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_MachineId_StartsAt",
                table: "Assignments",
                columns: new[] { "MachineId", "StartsAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_ProductionLineId",
                table: "Assignments",
                column: "ProductionLineId");

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_ShiftId",
                table: "Assignments",
                column: "ShiftId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditEvents_InspectionId_OccurredAt",
                table: "AuditEvents",
                columns: new[] { "InspectionId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ConfirmedDefects_DefectTypeId",
                table: "ConfirmedDefects",
                column: "DefectTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_ConfirmedDefects_ReviewId",
                table: "ConfirmedDefects",
                column: "ReviewId");

            migrationBuilder.CreateIndex(
                name: "IX_DefectTypes_Code",
                table: "DefectTypes",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Employees_Code",
                table: "Employees",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FabricLots_Code",
                table: "FabricLots",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Inspections_InspectedAt",
                table: "Inspections",
                column: "InspectedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Inspections_OperationRunId_Sequence",
                table: "Inspections",
                columns: new[] { "OperationRunId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Inspections_PreviousReworkId",
                table: "Inspections",
                column: "PreviousReworkId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Machines_Code",
                table: "Machines",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OperationRuns_AssignmentId_PerformedAt",
                table: "OperationRuns",
                columns: new[] { "AssignmentId", "PerformedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_OperationRuns_ProductionUnitId_OperationType",
                table: "OperationRuns",
                columns: new[] { "ProductionUnitId", "OperationType" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Predictions_AnalysisJobId",
                table: "Predictions",
                column: "AnalysisJobId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionLines_Code",
                table: "ProductionLines",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionUnits_ProducedAt",
                table: "ProductionUnits",
                column: "ProducedAt");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionUnits_SerialNumber",
                table: "ProductionUnits",
                column: "SerialNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionUnits_WorkOrderId",
                table: "ProductionUnits",
                column: "WorkOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductModels_Code",
                table: "ProductModels",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_InspectionId",
                table: "Reviews",
                column: "InspectionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_PredictionId",
                table: "Reviews",
                column: "PredictionId");

            migrationBuilder.CreateIndex(
                name: "IX_Reworks_ReviewId",
                table: "Reworks",
                column: "ReviewId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrders_Code",
                table: "WorkOrders",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrders_FabricLotId",
                table: "WorkOrders",
                column: "FabricLotId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrders_ProductionLineId",
                table: "WorkOrders",
                column: "ProductionLineId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrders_ProductModelId",
                table: "WorkOrders",
                column: "ProductModelId");

            migrationBuilder.AddForeignKey(
                name: "FK_AnalysisJobs_Inspections_InspectionId",
                table: "AnalysisJobs",
                column: "InspectionId",
                principalTable: "Inspections",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AuditEvents_Inspections_InspectionId",
                table: "AuditEvents",
                column: "InspectionId",
                principalTable: "Inspections",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ConfirmedDefects_Reviews_ReviewId",
                table: "ConfirmedDefects",
                column: "ReviewId",
                principalTable: "Reviews",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Inspections_Reworks_PreviousReworkId",
                table: "Inspections",
                column: "PreviousReworkId",
                principalTable: "Reworks",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // [başlangıç, bitiş) bitiş anında vardiya devrine izin verir.
            migrationBuilder.Sql("""
                CREATE EXTENSION IF NOT EXISTS btree_gist WITH SCHEMA public;
                ALTER TABLE "Assignments" ADD CONSTRAINT "EX_Assignment_MachineTime"
                    EXCLUDE USING gist ("MachineId" WITH =, tstzrange("StartsAt", "EndsAt", '[)') WITH &&);

                CREATE FUNCTION check_assignment() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1 FROM "Shifts" s WHERE s."Id" = NEW."ShiftId"
                        AND NEW."StartsAt" >= s."StartsAt" AND NEW."EndsAt" <= s."EndsAt"
                    ) THEN
                        RAISE EXCEPTION 'Atama vardiya sınırları dışında' USING ERRCODE = '23514';
                    END IF;
                    IF TG_OP = 'UPDATE' AND EXISTS (
                        SELECT 1 FROM "OperationRuns" r WHERE r."AssignmentId" = OLD."Id"
                        AND (r."PerformedAt" < NEW."StartsAt" OR r."PerformedAt" >= NEW."EndsAt"
                             OR (NEW."EmployeeId", NEW."MachineId", NEW."ProductionLineId", NEW."ShiftId")
                             <> (OLD."EmployeeId", OLD."MachineId", OLD."ProductionLineId", OLD."ShiftId"))
                    ) THEN
                        RAISE EXCEPTION 'Geçmiş operasyonun ataması değiştirilemez' USING ERRCODE = '23514';
                    END IF;
                    RETURN NEW;
                END $$;
                CREATE TRIGGER validate_assignment BEFORE INSERT OR UPDATE ON "Assignments"
                    FOR EACH ROW EXECUTE FUNCTION check_assignment();

                CREATE FUNCTION check_operation_assignment() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1 FROM "Assignments" a
                        JOIN "WorkOrders" w ON w."ProductionLineId" = a."ProductionLineId"
                        JOIN "ProductionUnits" u ON u."WorkOrderId" = w."Id"
                        WHERE a."Id" = NEW."AssignmentId" AND u."Id" = NEW."ProductionUnitId"
                        AND NEW."PerformedAt" >= a."StartsAt" AND NEW."PerformedAt" < a."EndsAt"
                        FOR SHARE OF a
                    ) THEN
                        RAISE EXCEPTION 'Operasyonun hattı veya zamanı atamayla uyuşmuyor' USING ERRCODE = '23514';
                    END IF;
                    RETURN NEW;
                END $$;
                CREATE TRIGGER validate_operation BEFORE INSERT OR UPDATE ON "OperationRuns"
                    FOR EACH ROW EXECUTE FUNCTION check_operation_assignment();

                CREATE FUNCTION check_follow_up() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    IF NEW."PreviousReworkId" IS NOT NULL AND NOT EXISTS (
                        SELECT 1 FROM "Reworks" r
                        JOIN "Reviews" v ON v."Id" = r."ReviewId"
                        JOIN "Inspections" i ON i."Id" = v."InspectionId"
                        WHERE r."Id" = NEW."PreviousReworkId" AND v."Decision" = 'Rework'
                        AND r."CompletedAt" <= NEW."InspectedAt"
                        AND i."OperationRunId" = NEW."OperationRunId" AND i."Sequence" + 1 = NEW."Sequence"
                    ) THEN
                        RAISE EXCEPTION 'Tekrar kontrolü aynı operasyonun tamamlanan düzeltmesini izlemeli'
                            USING ERRCODE = '23514';
                    END IF;
                    RETURN NEW;
                END $$;
                CREATE TRIGGER validate_follow_up BEFORE INSERT OR UPDATE ON "Inspections"
                    FOR EACH ROW EXECUTE FUNCTION check_follow_up();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AnalysisJobs_Inspections_InspectionId",
                table: "AnalysisJobs");

            migrationBuilder.DropForeignKey(
                name: "FK_Reviews_Inspections_InspectionId",
                table: "Reviews");

            migrationBuilder.DropTable(
                name: "AuditEvents");

            migrationBuilder.DropTable(
                name: "ConfirmedDefects");

            migrationBuilder.DropTable(
                name: "DefectTypes");

            migrationBuilder.DropTable(
                name: "Inspections");

            migrationBuilder.DropTable(
                name: "OperationRuns");

            migrationBuilder.DropTable(
                name: "Reworks");

            migrationBuilder.DropTable(
                name: "Assignments");

            migrationBuilder.DropTable(
                name: "ProductionUnits");

            migrationBuilder.DropTable(
                name: "Reviews");

            migrationBuilder.DropTable(
                name: "Employees");

            migrationBuilder.DropTable(
                name: "Machines");

            migrationBuilder.DropTable(
                name: "Shifts");

            migrationBuilder.DropTable(
                name: "WorkOrders");

            migrationBuilder.DropTable(
                name: "Predictions");

            migrationBuilder.DropTable(
                name: "FabricLots");

            migrationBuilder.DropTable(
                name: "ProductModels");

            migrationBuilder.DropTable(
                name: "ProductionLines");

            migrationBuilder.DropTable(
                name: "AnalysisJobs");

            migrationBuilder.Sql("""
                DROP FUNCTION check_follow_up();
                DROP FUNCTION check_operation_assignment();
                DROP FUNCTION check_assignment();
                """);
        }
    }
}
