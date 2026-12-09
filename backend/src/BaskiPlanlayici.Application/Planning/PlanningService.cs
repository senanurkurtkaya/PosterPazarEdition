using System.Globalization;
using BaskiPlanlayici.Application.Orders;
using BaskiPlanlayici.Domain.Placement;

namespace BaskiPlanlayici.Application.Planning;

/// <summary>
/// Aynı sipariş grubunu iki sıralamayla, aynı <see cref="SheetPlacer"/> algoritmasıyla planlar ve karşılaştırır.
/// </summary>
public static class PlanningService
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public static PlanCalculationDto Calculate(PlanSettings settings, IReadOnlyList<OrderLine> orders)
    {
        var settingErrors = settings.Validate();
        if (settingErrors.Count > 0)
        {
            throw new ArgumentException(string.Join(" ", settingErrors.Select(e => e.Message)), nameof(settings));
        }

        var spec = new SheetSpec(settings.SheetWidthMm, settings.SheetHeightMm, settings.MarginMm, settings.GapMm);
        var pieces = PieceExpander.Expand(orders);

        var comparison = SheetPlacer.Place(PieceOrdering.Apply(pieces, OrderingStrategy.CsvOrder), spec);
        var recommended = SheetPlacer.Place(PieceOrdering.Apply(pieces, OrderingStrategy.AreaDescending), spec);

        var comparisonDto = ToDto(PlanMethods.Comparison, "Karşılaştırma yöntemi",
            "Parçalar CSV sırasıyla işlendi.", comparison);
        var recommendedDto = ToDto(PlanMethods.Recommended, "Önerilen yöntem",
            "Parçalar alanına göre büyükten küçüğe işlendi; eşit alanlarda CSV sırası korundu.", recommended);

        return new PlanCalculationDto(
            settings,
            spec.UsableWidthMm,
            spec.UsableHeightMm,
            orders.Count,
            pieces.Count,
            comparisonDto,
            recommendedDto,
            Compare(comparison, recommended));
    }

    public static ComparisonSummaryDto Compare(PackingResult comparison, PackingResult recommended)
    {
        static HashSet<string> PlacedIds(PackingResult r) =>
            r.Sheets.SelectMany(s => s.Placements).Select(p => p.Piece.PieceId).ToHashSet(StringComparer.Ordinal);

        var same = PlacedIds(comparison).SetEquals(PlacedIds(recommended));
        var cm = PlanMetrics.From(comparison);
        var rm = PlanMetrics.From(recommended);
        var diff = cm.SheetCount - rm.SheetCount;

        if (!same)
        {
            return new ComparisonSummaryDto(false, diff, null,
                "İki yöntem farklı parça kümelerini yerleştirdi. Farklı miktarda poster basan iki planın kâğıt alanını " +
                "karşılaştırmak yanıltıcı olacağı için malzeme tasarrufu yüzdesi gösterilmiyor.");
        }

        if (cm.TotalSheetAreaMm2 == 0)
        {
            return new ComparisonSummaryDto(true, diff, null,
                "Hiç tabaka oluşturulmadığı için malzeme tasarrufu hesaplanamadı.");
        }

        var savings = Math.Round((cm.TotalSheetAreaMm2 - rm.TotalSheetAreaMm2) / cm.TotalSheetAreaMm2 * 100m, 2);
        return new ComparisonSummaryDto(true, diff, savings, null);
    }

    private static MethodResultDto ToDto(string method, string title, string description, PackingResult result)
    {
        var m = PlanMetrics.From(result);
        var sheets = result.Sheets
            .Select(s => new SheetDto(
                s.Index,
                result.Spec.WidthMm,
                result.Spec.HeightMm,
                s.Placements.Sum(p => p.Piece.AreaMm2),
                s.Placements
                    .Select(p => new PlacementDto(p.Piece.PieceId, p.Piece.OrderNumber, p.XMm, p.YMm, p.WidthMm, p.HeightMm, p.Rotated))
                    .ToList()))
            .ToList();

        var unplaced = result.Unplaced
            .GroupBy(u => u.Piece.OrderNumber)
            .Select(g =>
            {
                var first = g.First();
                return new UnplacedOrderDto(
                    g.Key,
                    first.Piece.WidthMm,
                    first.Piece.HeightMm,
                    g.Count(),
                    DescribeReason(first, result.Spec));
            })
            .ToList();

        return new MethodResultDto(
            method,
            title,
            description,
            new MetricsDto(m.SheetCount, m.TotalSheetAreaMm2, m.PlacedPieceAreaMm2, m.WasteRatio, m.PlacedPieceCount, m.UnplacedPieceCount),
            sheets,
            unplaced);
    }

    public static string DescribeReason(UnplacedPiece unplaced, SheetSpec spec)
    {
        var p = unplaced.Piece;
        var size = $"{Mm(p.WidthMm)} × {Mm(p.HeightMm)} mm";
        var usable = $"{Mm(spec.UsableWidthMm)} × {Mm(spec.UsableHeightMm)} mm";
        return unplaced.Reason switch
        {
            UnfitReason.FitsOnlyRotatedButRotationNotAllowed =>
                $"Poster ({size}) kullanılabilir alana ({usable}) bu yönde sığmıyor. 90° döndürülürse sığardı ancak bu sipariş için döndürme izni kapalı.",
            _ when p.AllowRotation =>
                $"Poster ({size}) kullanılabilir alandan ({usable}) büyük; döndürülmüş hali de sığmıyor.",
            _ => $"Poster ({size}) kullanılabilir alandan ({usable}) büyük.",
        };
    }

    private static string Mm(decimal value) => value.ToString("0.##", Tr);
}
