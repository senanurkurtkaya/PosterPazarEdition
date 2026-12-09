using BaskiPlanlayici.Application.Orders;
using BaskiPlanlayici.Application.Planning;

namespace BaskiPlanlayici.Application.Plans;

/// <summary>Kaydedilmiş plan: giriş ayarları, CSV içeriği, okunan siparişler ve iki yöntemin sonuçları.</summary>
public sealed record SavedPlan(
    Guid Id,
    string Name,
    DateTimeOffset CreatedAt,
    PlanSettings Settings,
    string CsvContent,
    IReadOnlyList<OrderLine> Orders,
    PlanCalculationDto Result);

public sealed record SavedPlanSummary(
    Guid Id,
    string Name,
    DateTimeOffset CreatedAt,
    PlanSettings Settings,
    int OrderCount,
    int PieceCount,
    int ComparisonSheetCount,
    int RecommendedSheetCount,
    int UnplacedPieceCount);

public interface ISavedPlanRepository
{
    Task AddAsync(SavedPlan plan, CancellationToken ct);

    Task<IReadOnlyList<SavedPlanSummary>> ListAsync(CancellationToken ct);

    Task<SavedPlan?> GetAsync(Guid id, CancellationToken ct);

    Task<bool> DeleteAsync(Guid id, CancellationToken ct);
}
