namespace BaskiPlanlayici.Application.Planning;

public static class PlanMethods
{
    public const string Comparison = "karsilastirma";
    public const string Recommended = "onerilen";
}

public sealed record PlacementDto(
    string PieceId,
    string OrderNumber,
    decimal XMm,
    decimal YMm,
    decimal WidthMm,
    decimal HeightMm,
    bool Rotated);

public sealed record SheetDto(int Index, decimal WidthMm, decimal HeightMm, decimal PlacedAreaMm2, IReadOnlyList<PlacementDto> Placements);

/// <summary>Bir siparişin yerleştirilemeyen parçaları (aynı siparişin tüm parçaları aynı ölçüdedir).</summary>
public sealed record UnplacedOrderDto(string OrderNumber, decimal WidthMm, decimal HeightMm, int PieceCount, string Reason);

public sealed record MetricsDto(
    int SheetCount,
    decimal TotalSheetAreaMm2,
    decimal PlacedPieceAreaMm2,
    decimal? WasteRatio,
    int PlacedPieceCount,
    int UnplacedPieceCount);

public sealed record MethodResultDto(
    string Method,
    string Title,
    string Description,
    MetricsDto Metrics,
    IReadOnlyList<SheetDto> Sheets,
    IReadOnlyList<UnplacedOrderDto> Unplaced);

/// <param name="SamePlacedPieces">İki yöntem tam olarak aynı parçaları mı yerleştirdi?</param>
/// <param name="SavingsPercent">Önerilen yöntemin karşılaştırmaya göre kâğıt alanı tasarrufu (%). Negatifse daha fazla kâğıt kullanmıştır. Hesaplanamıyorsa null.</param>
/// <param name="SavingsUnavailableReason">Tasarruf yüzdesi gösterilemiyorsa nedeni.</param>
public sealed record ComparisonSummaryDto(
    bool SamePlacedPieces,
    int SheetDifference,
    decimal? SavingsPercent,
    string? SavingsUnavailableReason);

public sealed record PlanCalculationDto(
    PlanSettings Settings,
    decimal UsableWidthMm,
    decimal UsableHeightMm,
    int OrderCount,
    int PieceCount,
    MethodResultDto Comparison,
    MethodResultDto Recommended,
    ComparisonSummaryDto Summary);
