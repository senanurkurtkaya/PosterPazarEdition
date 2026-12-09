using BaskiPlanlayici.Domain.Placement;
using static BaskiPlanlayici.Tests.TestHelpers;

namespace BaskiPlanlayici.Tests;

public class SheetPlacerTests
{
    [Fact]
    public void Placements_never_overlap_and_respect_margin_and_gap_on_a_mixed_set()
    {
        var spec = new SheetSpec(700, 1000, 12, 4);
        var sizes = new (decimal W, decimal H, bool R)[]
        {
            (210, 297, true), (500, 700, false), (148, 210, true), (300, 400, true), (420, 594, true),
            (99.5m, 210, false), (650, 120, true), (120, 650, false), (333.3m, 250, true), (50, 50, false),
        };
        var pieces = Enumerable.Range(0, 60)
            .Select(i => Piece(sizes[i % sizes.Length].W, sizes[i % sizes.Length].H, sizes[i % sizes.Length].R, seq: i))
            .ToList();

        foreach (var strategy in new[] { OrderingStrategy.CsvOrder, OrderingStrategy.AreaDescending })
        {
            var result = SheetPlacer.Place(PieceOrdering.Apply(pieces, strategy), spec);
            AssertValidLayout(result);
            Assert.Empty(result.Unplaced);
            Assert.Equal(60, result.AllPlacements().Count());
        }
    }

    [Fact]
    public void Margin_is_applied_on_all_four_sides()
    {
        var spec = new SheetSpec(500, 400, 20, 0);
        var exact = SheetPlacer.Place([Piece(460, 360)], spec);
        var placed = Assert.Single(exact.AllPlacements());
        Assert.Equal(20, placed.XMm);
        Assert.Equal(20, placed.YMm);

        var tooWide = SheetPlacer.Place([Piece(460.01m, 360)], spec);
        Assert.Empty(tooWide.Sheets);
        Assert.Single(tooWide.Unplaced);

        var tooTall = SheetPlacer.Place([Piece(460, 360.01m)], spec);
        Assert.Single(tooTall.Unplaced);
    }

    [Fact]
    public void Gap_is_kept_between_posters_but_not_required_at_the_margin()
    {
        // Kullanılabilir genişlik 205: iki 100 mm poster + 5 mm boşluk tam sığar.
        var spec = new SheetSpec(225, 120, 10, 5);
        var fits = SheetPlacer.Place([Piece(100, 100), Piece(100, 100)], spec);
        Assert.Single(fits.Sheets);
        var xs = fits.AllPlacements().Select(p => p.XMm).Order().ToArray();
        Assert.Equal(new[] { 10m, 115m }, xs);

        // Boşluk 6 mm olursa ikinci poster aynı tabakaya sığmaz.
        var wider = SheetPlacer.Place([Piece(100, 100), Piece(100, 100)], spec with { GapMm = 6 });
        Assert.Equal(2, wider.Sheets.Count);
        AssertValidLayout(wider);
    }

    [Fact]
    public void Piece_is_rotated_only_when_rotation_is_allowed()
    {
        // Kullanılabilir alan 150 × 350; 300 × 100 poster yalnızca döndürülürse sığar.
        var spec = new SheetSpec(170, 370, 10, 0);

        var allowed = SheetPlacer.Place([Piece(300, 100, rotate: true)], spec);
        var p = Assert.Single(allowed.AllPlacements());
        Assert.True(p.Rotated);
        Assert.Equal(100, p.WidthMm);
        Assert.Equal(300, p.HeightMm);

        var forbidden = SheetPlacer.Place([Piece(300, 100, rotate: false)], spec);
        Assert.Empty(forbidden.Sheets);
        var u = Assert.Single(forbidden.Unplaced);
        Assert.Equal(UnfitReason.FitsOnlyRotatedButRotationNotAllowed, u.Reason);
    }

    [Fact]
    public void Rotation_is_not_used_to_save_space_when_not_allowed()
    {
        // 200 × 100 posterler döndürülse 1 tabakaya 2 tane sığardı; izin olmadığı için ikinci tabaka açılır.
        var spec = new SheetSpec(200, 210, 0, 0);
        var result = SheetPlacer.Place([Piece(200, 100), Piece(100, 200), Piece(200, 100)], spec);
        AssertValidLayout(result);
        Assert.All(result.AllPlacements(), p => Assert.False(p.Rotated));
    }

    [Fact]
    public void Unfit_piece_is_reported_and_does_not_block_remaining_pieces()
    {
        var spec = new SheetSpec(700, 1000, 10, 5);
        var pieces = new[]
        {
            Piece(200, 200, order: "A"),
            Piece(2000, 300, rotate: true, order: "DEV"),
            Piece(200, 200, order: "B"),
        };

        var result = SheetPlacer.Place(pieces, spec);
        var unplaced = Assert.Single(result.Unplaced);
        Assert.Equal("DEV", unplaced.Piece.OrderNumber);
        Assert.Equal(UnfitReason.ExceedsUsableArea, unplaced.Reason);
        Assert.Equal(new[] { "A", "B" }, result.AllPlacements().Select(p => p.Piece.OrderNumber));
        Assert.Single(result.Sheets);
    }

    [Fact]
    public void Only_unfit_pieces_produce_no_sheets_and_waste_is_undefined()
    {
        var result = SheetPlacer.Place([Piece(5000, 5000)], new SheetSpec(700, 1000, 10, 5));
        Assert.Empty(result.Sheets);
        var metrics = PlanMetrics.From(result);
        Assert.Equal(0, metrics.SheetCount);
        Assert.Null(metrics.WasteRatio);
        Assert.Equal(1, metrics.UnplacedPieceCount);
    }

    [Fact]
    public void Same_input_always_produces_the_same_output()
    {
        var spec = new SheetSpec(700, 1000, 10, 5);
        var pieces = Enumerable.Range(0, 80)
            .Select(i => Piece(80 + (i * 37 % 300), 60 + (i * 53 % 400), rotate: i % 3 != 0, seq: i))
            .ToList();

        string Snapshot(IEnumerable<PlacementPiece> input) =>
            string.Join("|", SheetPlacer.Place(PieceOrdering.Apply(input, OrderingStrategy.AreaDescending), spec).Sheets
                .Select(s => $"{s.Index}:" + string.Join(";", s.Placements.Select(p => $"{p.Piece.PieceId}@{p.XMm},{p.YMm},{p.Rotated}"))));

        var first = Snapshot(pieces);
        Assert.Equal(first, Snapshot(pieces));
        // Girdi listesinin bellekteki sırası değişse bile sonuç CSV sırasına (Sequence) bağlı kalır.
        Assert.Equal(first, Snapshot(pieces.AsEnumerable().Reverse().ToList()));
    }

    [Fact]
    public void Area_descending_ordering_keeps_csv_order_for_ties()
    {
        var pieces = new[]
        {
            Piece(100, 100, seq: 0, order: "kucuk"),
            Piece(200, 50, seq: 1, order: "esit-1"),
            Piece(300, 300, seq: 2, order: "buyuk"),
            Piece(50, 200, seq: 3, order: "esit-2"),
            Piece(100, 100, seq: 4, order: "esit-3"),
        };

        var ordered = PieceOrdering.Apply(pieces, OrderingStrategy.AreaDescending).Select(p => p.OrderNumber);
        Assert.Equal(new[] { "buyuk", "kucuk", "esit-1", "esit-2", "esit-3" }, ordered);

        var csv = PieceOrdering.Apply(pieces.Reverse(), OrderingStrategy.CsvOrder).Select(p => p.Sequence);
        Assert.Equal(new[] { 0, 1, 2, 3, 4 }, csv);
    }

    [Fact]
    public void Waste_ratio_uses_full_sheet_area()
    {
        var spec = new SheetSpec(100, 100, 0, 0);
        var result = SheetPlacer.Place([Piece(50, 100), Piece(50, 50)], spec);
        var m = PlanMetrics.From(result);
        Assert.Equal(1, m.SheetCount);
        Assert.Equal(10000, m.TotalSheetAreaMm2);
        Assert.Equal(7500, m.PlacedPieceAreaMm2);
        Assert.Equal(0.25m, m.WasteRatio);
    }
}
