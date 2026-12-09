namespace BaskiPlanlayici.Domain.Placement;

/// <summary>Tabaka üzerindeki bir posterin konumu. X/Y tabakanın sol üst köşesine göredir (kenar payı dahil).</summary>
/// <param name="WidthMm">Tabaka üzerindeki (döndürme uygulanmış) genişlik.</param>
/// <param name="HeightMm">Tabaka üzerindeki (döndürme uygulanmış) yükseklik.</param>
public sealed record PlacedPiece(
    PlacementPiece Piece,
    decimal XMm,
    decimal YMm,
    decimal WidthMm,
    decimal HeightMm,
    bool Rotated);

public sealed record SheetLayout(int Index, IReadOnlyList<PlacedPiece> Placements);

public enum UnfitReason
{
    /// <summary>Parça hiçbir yönde kullanılabilir alana sığmıyor.</summary>
    ExceedsUsableArea,

    /// <summary>Parça döndürülürse sığardı ama döndürme izni yok.</summary>
    FitsOnlyRotatedButRotationNotAllowed,
}

public sealed record UnplacedPiece(PlacementPiece Piece, UnfitReason Reason);

public sealed record PackingResult(
    SheetSpec Spec,
    IReadOnlyList<SheetLayout> Sheets,
    IReadOnlyList<UnplacedPiece> Unplaced);
