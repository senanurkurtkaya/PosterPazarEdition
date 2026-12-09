namespace BaskiPlanlayici.Domain.Placement;

/// <summary>
/// Bir yerleşim sonucunun malzeme metrikleri (mm ve mm²).
/// Fire oranı = (toplam tabaka alanı - yerleştirilen poster alanı) / toplam tabaka alanı.
/// Tabaka yoksa fire oranı tanımsızdır (<c>null</c>).
/// </summary>
public sealed record PlanMetrics(
    int SheetCount,
    decimal TotalSheetAreaMm2,
    decimal PlacedPieceAreaMm2,
    decimal? WasteRatio,
    int PlacedPieceCount,
    int UnplacedPieceCount)
{
    public static PlanMetrics From(PackingResult result)
    {
        var sheetCount = result.Sheets.Count;
        var sheetArea = sheetCount * result.Spec.AreaMm2;
        var placed = result.Sheets.SelectMany(s => s.Placements).ToList();
        var placedArea = placed.Sum(p => p.Piece.AreaMm2);
        decimal? waste = sheetCount == 0 ? null : (sheetArea - placedArea) / sheetArea;
        return new PlanMetrics(sheetCount, sheetArea, placedArea, waste, placed.Count, result.Unplaced.Count);
    }
}
