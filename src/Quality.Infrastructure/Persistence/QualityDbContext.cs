using Microsoft.EntityFrameworkCore;
using Quality.Domain.Production;
using Quality.Domain.QualityControl;

namespace Quality.Infrastructure.Persistence;

public sealed class QualityDbContext(DbContextOptions<QualityDbContext> options) : DbContext(options)
{
    public DbSet<SupplyRequest> SupplyRequests => Set<SupplyRequest>();
    public DbSet<ProductModel> ProductModels => Set<ProductModel>();
    public DbSet<FabricLot> FabricLots => Set<FabricLot>();
    public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();
    public DbSet<PlanSnapshot> Plans => Set<PlanSnapshot>();
    public DbSet<ProductionUnit> ProductionUnits => Set<ProductionUnit>();
    public DbSet<ProductionLine> ProductionLines => Set<ProductionLine>();
    public DbSet<Machine> Machines => Set<Machine>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Shift> Shifts => Set<Shift>();
    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<OperationRun> OperationRuns => Set<OperationRun>();
    public DbSet<Inspection> Inspections => Set<Inspection>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<DefectType> DefectTypes => Set<DefectType>();
    public DbSet<ConfirmedDefect> ConfirmedDefects => Set<ConfirmedDefect>();
    public DbSet<Rework> Reworks => Set<Rework>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<AnalysisJob> AnalysisJobs => Set<AnalysisJob>();
    public DbSet<Prediction> Predictions => Set<Prediction>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<SupplyRequest>().HasIndex(x=>x.Number).IsUnique();
        model.Entity<ProductModel>().HasIndex(x=>x.ImageKey).IsUnique();
        ConfigureProduction(model);
        ConfigureQuality(model);

        // Bir üst kaydın silinmesi üretim veya kontrol geçmişini silmemeli.
        foreach (var key in model.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
            key.DeleteBehavior = DeleteBehavior.Restrict;
    }

    private static void ConfigureProduction(ModelBuilder model)
    {
        model.Entity<ProductModel>().HasIndex(x => x.Code).IsUnique();
        model.Entity<ProductModel>().ToTable(t => t.HasCheckConstraint("CK_Product_Duration", "\"MinutesPerSet\" BETWEEN 1 AND 420"));
        model.Entity<PlanSnapshot>().Property(p => p.Schedule).HasColumnType("jsonb");
        model.Entity<FabricLot>().HasIndex(x => x.Code).IsUnique();
        model.Entity<FabricLot>().ToTable(t => t.HasCheckConstraint("CK_FabricLot_Reference", """
            num_nulls("ReferenceProfile", "ReferencePhotos", "ReferencedAt") IN (0, 3)
            """));
        model.Entity<ProductionLine>().HasIndex(x => x.Code).IsUnique();
        model.Entity<Machine>().HasIndex(x => x.Code).IsUnique();
        model.Entity<Employee>().HasIndex(x => x.Code).IsUnique();

        var orders = model.Entity<WorkOrder>();
        orders.HasIndex(x => x.Code).IsUnique();
        orders.HasIndex(x => x.OrderNumber).IsUnique();
        orders.HasIndex(x => x.DueOn);
        orders.ToTable(t => t.HasCheckConstraint("CK_WorkOrder_Dates", "\"DueOn\" >= \"ReceivedOn\""));
        orders.ToTable(t => t.HasCheckConstraint("CK_WorkOrder_Quantity", """
            "PlannedQuantity" > 0
            """));
        orders.HasMany(x => x.Units).WithOne(x => x.WorkOrder).HasForeignKey(x => x.WorkOrderId);
        model.Entity<ProductionUnit>().HasIndex(x => x.SerialNumber).IsUnique();
        model.Entity<ProductionUnit>().HasIndex(x => x.ProducedAt);

        model.Entity<Shift>().ToTable(t => t.HasCheckConstraint("CK_Shift_Time", "\"EndsAt\" > \"StartsAt\""));
        model.Entity<Assignment>().ToTable(t => t.HasCheckConstraint("CK_Assignment_Time", "\"EndsAt\" > \"StartsAt\""));
        model.Entity<Assignment>().HasIndex(x => new { x.MachineId, x.StartsAt });
        // Tek setin aynı operasyonundaki tekrarlar yeni bir Inspection olarak kaydedilir.
        model.Entity<OperationRun>().HasIndex(x => new { x.ProductionUnitId, x.OperationType }).IsUnique();
        model.Entity<OperationRun>().HasIndex(x => new { x.AssignmentId, x.PerformedAt });
    }

    private static void ConfigureQuality(ModelBuilder model)
    {
        var inspections = model.Entity<Inspection>();
        inspections.HasIndex(x => new { x.OperationRunId, x.Sequence }).IsUnique();
        inspections.HasIndex(x => x.InspectedAt);
        inspections.HasOne(x => x.PreviousRework).WithOne(x => x.FollowUp)
            .HasForeignKey<Inspection>(x => x.PreviousReworkId);
        inspections.ToTable(t => t.HasCheckConstraint("CK_Inspection_Sequence", """
            ("Sequence" = 1 AND "PreviousReworkId" IS NULL)
            OR ("Sequence" > 1 AND "PreviousReworkId" IS NOT NULL)
            """));

        var reviews = model.Entity<Review>();
        reviews.HasOne(x => x.Inspection).WithOne(x => x.Review).HasForeignKey<Review>(x => x.InspectionId);
        reviews.Property(x => x.Decision).HasConversion<string>();
        reviews.ToTable(t => t.HasCheckConstraint("CK_Review_Decision", """
            "Decision" = 'Accept' OR
            ("Decision" IN ('Rework', 'Hold') AND length(trim(coalesce("Reason", ''))) > 0)
            """));
        model.Entity<DefectType>().HasIndex(x => x.Code).IsUnique();
        model.Entity<Rework>().HasOne(x => x.Review).WithOne(x => x.Rework)
            .HasForeignKey<Rework>(x => x.ReviewId);
        model.Entity<Rework>().ToTable(t => t.HasCheckConstraint("CK_Rework_Time", """
            "CompletedAt" IS NULL OR ("CompletedAt" >= "OpenedAt" AND length(trim(coalesce("ActionTaken", ''))) > 0)
            """));
        model.Entity<AuditEvent>().HasIndex(x => new { x.InspectionId, x.OccurredAt });

        var jobs = model.Entity<AnalysisJob>();
        jobs.HasIndex(x => x.RequestId).IsUnique();
        jobs.HasIndex(x => new { x.Status, x.CreatedAt });
        jobs.Property(x => x.Status).HasConversion<string>();
        jobs.ToTable(t => t.HasCheckConstraint("CK_AnalysisJob_Status", """
            "Attempts" >= 0 AND "Status" IN ('Pending', 'Processing', 'Completed', 'Failed')
            """));
        var predictions = model.Entity<Prediction>();
        predictions.HasOne(x => x.AnalysisJob).WithOne(x => x.Prediction)
            .HasForeignKey<Prediction>(x => x.AnalysisJobId);
        predictions.Property(x => x.RegionsJson).HasColumnType("jsonb");
        predictions.ToTable(t => t.HasCheckConstraint("CK_Prediction_Result", """
            "InferenceMs" >= 0 AND jsonb_typeof("RegionsJson") = 'array'
            """));
    }
}
