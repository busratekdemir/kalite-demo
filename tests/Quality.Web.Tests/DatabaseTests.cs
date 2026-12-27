using Microsoft.EntityFrameworkCore;
using Npgsql;
using Quality.Domain.QualityControl;
using Quality.Infrastructure.Persistence;

namespace Quality.Web.Tests;

[Collection("PostgreSQL")]
public class DatabaseTests(PostgresFixture fixture)
{
    [Fact]
    public async Task SeedTwice_PreservesProductionAndFirstPassCounts()
    {
        await using var db = fixture.OpenContext();
        var before = await db.ProductionUnits.CountAsync();
        await DemoData.SeedAsync(db);
        Assert.Equal(3534, before);
        Assert.Equal(before, await db.ProductionUnits.CountAsync());
        var units = db.ProductionUnits.Where(x => x.WorkOrder.Code == "IE-0001");
        var controls = db.Inspections.Where(x => x.OperationRun.ProductionUnit.WorkOrder.Code == "IE-0001");
        var reviews = db.Reviews.Where(x => x.Inspection.OperationRun.ProductionUnit.WorkOrder.Code == "IE-0001");
        Assert.Equal(10, await units.CountAsync());
        Assert.Equal(11, await controls.CountAsync());
        Assert.Equal(3, await reviews.SelectMany(x => x.Defects).CountAsync());
        var first = reviews.Where(x => x.Inspection.Sequence == 1);
        Assert.Equal(9, await first.CountAsync());
        Assert.Equal(7, await first.CountAsync(x => x.Decision == Decision.Accept));
        Assert.Equal(8, await reviews.CountAsync(x => x.Decision == Decision.Accept));
        var assignments = await db.OperationRuns.Where(x => x.ProductionUnit.WorkOrder.Code == "IE-0001").OrderBy(r => r.PerformedAt)
            .Select(r => r.Assignment.Employee.Code).ToListAsync();
        Assert.Equal("P01", assignments.First());
        Assert.Equal("P02", assignments.Last());
    }

    [Fact]
    public async Task ModelResult_DoesNotDecidePendingInspection()
    {
        await using var db = fixture.OpenContext();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var pending = await db.Inspections.SingleAsync(x => x.Review == null && x.OperationRun.ProductionUnit.WorkOrder.Code == "IE-0001");
        var job = new AnalysisJob
        {
            Inspection = pending, CreatedAt = DateTime.UtcNow,
            Status = AnalysisStatus.Completed, Attempts = 1,
            Prediction = new Prediction { ModelVersion = "test", Score = 0.9, Threshold = 0.5 }
        };
        db.AnalysisJobs.Add(job);
        await db.SaveChangesAsync();
        Assert.False(await db.Reviews.AnyAsync(x => x.InspectionId == pending.Id));
        Assert.Equal(1, await db.Predictions.CountAsync());
        db.AnalysisJobs.Add(new AnalysisJob
        {
            Inspection = pending, RequestId = job.RequestId, CreatedAt = DateTime.UtcNow
        });
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Equal(PostgresErrorCodes.UniqueViolation, Assert.IsType<PostgresException>(error.InnerException).SqlState);
    }

    [Theory]
    [InlineData("""UPDATE "WorkOrders" SET "PlannedQuantity" = 0""", PostgresErrorCodes.CheckViolation)]
    [InlineData("""UPDATE "ProductionUnits" SET "SerialNumber" = 'SET-0001'""", PostgresErrorCodes.UniqueViolation)]
    [InlineData("""DELETE FROM "Machines" """, PostgresErrorCodes.RestrictViolation)]
    [InlineData("""UPDATE "OperationRuns" SET "PerformedAt" = '2026-12-25 00:00:00+00'""", PostgresErrorCodes.CheckViolation)]
    [InlineData("""UPDATE "Assignments" SET "EmployeeId" = (SELECT "Id" FROM "Employees" WHERE "Code" = 'P02')""", PostgresErrorCodes.CheckViolation)]
    [InlineData("""UPDATE "Inspections" SET "OperationRunId" = (SELECT min("Id") FROM "OperationRuns" WHERE "Id" <> "Inspections"."OperationRunId") WHERE "Sequence" = 2""", PostgresErrorCodes.CheckViolation)]
    [InlineData("""
        INSERT INTO "Assignments" ("MachineId", "EmployeeId", "ShiftId", "ProductionLineId", "StartsAt", "EndsAt")
        SELECT "MachineId", "EmployeeId", "ShiftId", "ProductionLineId", "StartsAt", "EndsAt" FROM "Assignments" LIMIT 1
        """, PostgresErrorCodes.ExclusionViolation)]
    [InlineData("""
        INSERT INTO "Reviews" ("InspectionId", "Decision", "ReviewerKey", "ReviewedAt")
        SELECT "InspectionId", 'Accept', 'test', now() FROM "Reviews" LIMIT 1
        """, PostgresErrorCodes.UniqueViolation)]
    public async Task Postgres_RejectsInvalidData(string sql, string expectedState)
    {
        await using var db = fixture.OpenContext();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var error = await Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlRawAsync(sql));
        Assert.Equal(expectedState, error.SqlState);
    }
}
