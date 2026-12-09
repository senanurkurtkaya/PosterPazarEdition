namespace BaskiPlanlayici.Domain.Placement;

public enum OrderingStrategy
{
    /// <summary>Karşılaştırma yöntemi: parçalar CSV sırasıyla işlenir.</summary>
    CsvOrder,

    /// <summary>Önerilen yöntem: parçalar alanına göre büyükten küçüğe işlenir; eşitlikte CSV sırası korunur.</summary>
    AreaDescending,
}

public static class PieceOrdering
{
    public static IReadOnlyList<PlacementPiece> Apply(IEnumerable<PlacementPiece> pieces, OrderingStrategy strategy) =>
        strategy switch
        {
            OrderingStrategy.CsvOrder => pieces.OrderBy(p => p.Sequence).ToList(),
            // OrderBy/ThenBy kararlıdır; Sequence ile açıkça eşitlik bozmak sonucu girdi sırasından da bağımsız kılar.
            OrderingStrategy.AreaDescending => pieces
                .OrderByDescending(p => p.AreaMm2)
                .ThenBy(p => p.Sequence)
                .ToList(),
            _ => throw new ArgumentOutOfRangeException(nameof(strategy), strategy, null),
        };
}
