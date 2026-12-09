using BaskiPlanlayici.Domain.Placement;

namespace BaskiPlanlayici.Application.Orders;

/// <summary>Sipariş satırlarını adet kadar ayrı yerleşim parçasına açar. Parçalar CSV sırasını korur.</summary>
public static class PieceExpander
{
    public static IReadOnlyList<PlacementPiece> Expand(IEnumerable<OrderLine> orders)
    {
        var pieces = new List<PlacementPiece>();
        var sequence = 0;
        foreach (var order in orders)
        {
            for (var copy = 1; copy <= order.Quantity; copy++)
            {
                pieces.Add(new PlacementPiece(
                    $"{order.OrderNumber}#{copy}",
                    order.OrderNumber,
                    sequence++,
                    order.WidthMm,
                    order.HeightMm,
                    order.AllowRotation));
            }
        }

        return pieces;
    }
}
