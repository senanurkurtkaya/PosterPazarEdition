using Microsoft.EntityFrameworkCore;

namespace BaskiPlanlayici.Infrastructure.Persistence;

public sealed class PlannerDbContext(DbContextOptions<PlannerDbContext> options) : DbContext(options)
{
    public DbSet<SavedPlanEntity> SavedPlans => Set<SavedPlanEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var plan = modelBuilder.Entity<SavedPlanEntity>();
        plan.ToTable("saved_plans");
        plan.HasKey(p => p.Id);
        plan.Property(p => p.Id).HasColumnName("id");
        plan.Property(p => p.Name).HasColumnName("name").HasMaxLength(120).IsRequired();
        plan.Property(p => p.CreatedAt).HasColumnName("created_at");
        plan.Property(p => p.SheetWidthMm).HasColumnName("sheet_width_mm").HasPrecision(10, 2);
        plan.Property(p => p.SheetHeightMm).HasColumnName("sheet_height_mm").HasPrecision(10, 2);
        plan.Property(p => p.MarginMm).HasColumnName("margin_mm").HasPrecision(10, 2);
        plan.Property(p => p.GapMm).HasColumnName("gap_mm").HasPrecision(10, 2);
        plan.Property(p => p.OrderCount).HasColumnName("order_count");
        plan.Property(p => p.PieceCount).HasColumnName("piece_count");
        plan.Property(p => p.ComparisonSheetCount).HasColumnName("comparison_sheet_count");
        plan.Property(p => p.RecommendedSheetCount).HasColumnName("recommended_sheet_count");
        plan.Property(p => p.UnplacedPieceCount).HasColumnName("unplaced_piece_count");
        plan.Property(p => p.CsvContent).HasColumnName("csv_content").IsRequired();
        plan.Property(p => p.OrdersJson).HasColumnName("orders").HasColumnType("jsonb").IsRequired();
        plan.Property(p => p.ResultJson).HasColumnName("result").HasColumnType("jsonb").IsRequired();
        plan.HasIndex(p => p.CreatedAt);
    }
}
