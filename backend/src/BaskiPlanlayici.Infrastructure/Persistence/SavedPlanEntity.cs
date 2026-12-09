namespace BaskiPlanlayici.Infrastructure.Persistence;

/// <summary>Veritabanı satırı. Ayarlar sütun olarak, siparişler ve iki yöntemin sonuçları jsonb olarak saklanır.</summary>
public sealed class SavedPlanEntity
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public decimal SheetWidthMm { get; set; }

    public decimal SheetHeightMm { get; set; }

    public decimal MarginMm { get; set; }

    public decimal GapMm { get; set; }

    public int OrderCount { get; set; }

    public int PieceCount { get; set; }

    public int ComparisonSheetCount { get; set; }

    public int RecommendedSheetCount { get; set; }

    public int UnplacedPieceCount { get; set; }

    public string CsvContent { get; set; } = string.Empty;

    public string OrdersJson { get; set; } = "[]";

    public string ResultJson { get; set; } = "{}";
}
