using System.Text.Json;
using BaskiPlanlayici.Application.Orders;
using BaskiPlanlayici.Application.Planning;
using BaskiPlanlayici.Application.Plans;
using Microsoft.EntityFrameworkCore;

namespace BaskiPlanlayici.Infrastructure.Persistence;

public sealed class EfSavedPlanRepository(PlannerDbContext db) : ISavedPlanRepository
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task AddAsync(SavedPlan plan, CancellationToken ct)
    {
        db.SavedPlans.Add(new SavedPlanEntity
        {
            Id = plan.Id,
            Name = plan.Name,
            CreatedAt = plan.CreatedAt,
            SheetWidthMm = plan.Settings.SheetWidthMm,
            SheetHeightMm = plan.Settings.SheetHeightMm,
            MarginMm = plan.Settings.MarginMm,
            GapMm = plan.Settings.GapMm,
            OrderCount = plan.Result.OrderCount,
            PieceCount = plan.Result.PieceCount,
            ComparisonSheetCount = plan.Result.Comparison.Metrics.SheetCount,
            RecommendedSheetCount = plan.Result.Recommended.Metrics.SheetCount,
            UnplacedPieceCount = plan.Result.Recommended.Metrics.UnplacedPieceCount,
            CsvContent = plan.CsvContent,
            OrdersJson = JsonSerializer.Serialize(plan.Orders, Json),
            ResultJson = JsonSerializer.Serialize(plan.Result, Json),
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<SavedPlanSummary>> ListAsync(CancellationToken ct)
    {
        var rows = await db.SavedPlans
            .AsNoTracking()
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new
            {
                p.Id, p.Name, p.CreatedAt, p.SheetWidthMm, p.SheetHeightMm, p.MarginMm, p.GapMm,
                p.OrderCount, p.PieceCount, p.ComparisonSheetCount, p.RecommendedSheetCount, p.UnplacedPieceCount,
            })
            .ToListAsync(ct);

        return rows
            .Select(p => new SavedPlanSummary(
                p.Id, p.Name, p.CreatedAt,
                new PlanSettings(p.SheetWidthMm, p.SheetHeightMm, p.MarginMm, p.GapMm),
                p.OrderCount, p.PieceCount, p.ComparisonSheetCount, p.RecommendedSheetCount, p.UnplacedPieceCount))
            .ToList();
    }

    public async Task<SavedPlan?> GetAsync(Guid id, CancellationToken ct)
    {
        var p = await db.SavedPlans.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (p is null)
        {
            return null;
        }

        return new SavedPlan(
            p.Id,
            p.Name,
            p.CreatedAt,
            new PlanSettings(p.SheetWidthMm, p.SheetHeightMm, p.MarginMm, p.GapMm),
            p.CsvContent,
            JsonSerializer.Deserialize<List<OrderLine>>(p.OrdersJson, Json) ?? [],
            JsonSerializer.Deserialize<PlanCalculationDto>(p.ResultJson, Json)
                ?? throw new InvalidOperationException($"Plan sonucu okunamadı: {p.Id}"));
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct) =>
        await db.SavedPlans.Where(p => p.Id == id).ExecuteDeleteAsync(ct) > 0;
}
