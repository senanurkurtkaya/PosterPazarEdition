namespace BaskiPlanlayici.Domain.Placement;

/// <summary>
/// Deterministik yerleştirme algoritması. Veritabanı, HTTP veya saat gibi dış bağımlılığı yoktur;
/// aynı parça listesi ve aynı <see cref="SheetSpec"/> her zaman aynı sonucu verir.
///
/// Yaklaşım: "First Fit" tabaka seçimi + tabaka içinde MaxRects / Bottom-Left konumlandırma.
/// 1. Boş bir tabakaya hiçbir izinli yönde sığmayan parçalar en baştan "yerleştirilemedi" olarak ayrılır.
///    Böylece tek bir parça planlamanın geri kalanını engellemez.
/// 2. Kalan parçalar verilen sırayla işlenir. Her parça için açık tabakalar oluşturulma sırasıyla denenir;
///    parça sığdığı ilk tabakaya yerleştirilir. Hiçbirine sığmazsa yeni tabaka açılır.
/// 3. Bir tabaka içinde en üstteki, eşitlikte en soldaki boş konum seçilir. Döndürme izni varsa iki yön de
///    denenir; konumlar eşitse döndürülmemiş yön tercih edilir.
///
/// Sıralama bu sınıfın sorumluluğu değildir (bkz. <see cref="PieceOrdering"/>); bu sayede iki yöntem
/// birebir aynı algoritmayı kullanır ve aradaki fark yalnızca sıralamadan gelir.
/// </summary>
public static class SheetPlacer
{
    public static PackingResult Place(IReadOnlyList<PlacementPiece> orderedPieces, SheetSpec spec)
    {
        ArgumentNullException.ThrowIfNull(orderedPieces);
        ArgumentNullException.ThrowIfNull(spec);
        if (!spec.HasUsableArea)
        {
            throw new ArgumentException("Tabakada kullanılabilir alan yok.", nameof(spec));
        }

        var usableW = spec.UsableWidthMm;
        var usableH = spec.UsableHeightMm;
        var gap = spec.GapMm;

        var unplaced = new List<UnplacedPiece>();
        var sheets = new List<(MaxRectsSheet Free, List<PlacedPiece> Placements)>();

        foreach (var piece in orderedPieces)
        {
            if (piece.WidthMm <= 0 || piece.HeightMm <= 0)
            {
                throw new ArgumentException($"Geçersiz parça ölçüsü: {piece.PieceId}", nameof(orderedPieces));
            }

            var fitsAsIs = piece.WidthMm <= usableW && piece.HeightMm <= usableH;
            var fitsRotated = piece.HeightMm <= usableW && piece.WidthMm <= usableH;
            if (!fitsAsIs && !(piece.AllowRotation && fitsRotated))
            {
                var reason = fitsRotated && !piece.AllowRotation
                    ? UnfitReason.FitsOnlyRotatedButRotationNotAllowed
                    : UnfitReason.ExceedsUsableArea;
                unplaced.Add(new UnplacedPiece(piece, reason));
                continue;
            }

            var placed = false;
            foreach (var sheet in sheets)
            {
                if (TryPlace(sheet.Free, sheet.Placements, piece, spec))
                {
                    placed = true;
                    break;
                }
            }

            if (!placed)
            {
                var sheet = (Free: new MaxRectsSheet(usableW + gap, usableH + gap), Placements: new List<PlacedPiece>());
                sheets.Add(sheet);
                if (!TryPlace(sheet.Free, sheet.Placements, piece, spec))
                {
                    // Ön kontrol boş tabakaya sığmayı garanti ettiği için buraya düşülmemelidir.
                    throw new InvalidOperationException($"Parça boş tabakaya yerleştirilemedi: {piece.PieceId}");
                }
            }
        }

        var layouts = sheets
            .Select((s, i) => new SheetLayout(i + 1, s.Placements.AsReadOnly()))
            .ToList();
        return new PackingResult(spec, layouts, unplaced);
    }

    private static bool TryPlace(MaxRectsSheet free, List<PlacedPiece> placements, PlacementPiece piece, SheetSpec spec)
    {
        var gap = spec.GapMm;
        var best = free.FindPosition(piece.WidthMm + gap, piece.HeightMm + gap);
        var rotated = false;

        if (piece.AllowRotation && piece.WidthMm != piece.HeightMm)
        {
            var alt = free.FindPosition(piece.HeightMm + gap, piece.WidthMm + gap);
            if (alt is not null && (best is null || IsBetter(alt.Value, best.Value)))
            {
                best = alt;
                rotated = true;
            }
        }

        if (best is null)
        {
            return false;
        }

        free.Occupy(best.Value);
        var w = rotated ? piece.HeightMm : piece.WidthMm;
        var h = rotated ? piece.WidthMm : piece.HeightMm;
        placements.Add(new PlacedPiece(piece, spec.MarginMm + best.Value.X, spec.MarginMm + best.Value.Y, w, h, rotated));
        return true;
    }

    private static bool IsBetter(Rect candidate, Rect current) =>
        candidate.Y < current.Y || (candidate.Y == current.Y && candidate.X < current.X);
}
