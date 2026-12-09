using BaskiPlanlayici.Application.Orders;
using BaskiPlanlayici.Application.Planning;
using BaskiPlanlayici.Application.Plans;
using BaskiPlanlayici.Domain.Placement;
using static BaskiPlanlayici.Tests.TestHelpers;

namespace BaskiPlanlayici.Tests;

public class PlanningServiceTests
{
    private static readonly PlanSettings DemoSettings = new(700, 1000, 10, 5);

    private static PlanCalculationDto CalculateSample(string file)
    {
        var csv = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "samples", file));
        var outcome = PlanWorkflow.Calculate(csv, DemoSettings);
        Assert.True(outcome.Succeeded, string.Join(", ", outcome.CsvErrors.Select(e => e.Message)));
        return outcome.Value!;
    }

    [Fact]
    public void Demo_1_sorting_by_area_uses_fewer_sheets()
    {
        var r = CalculateSample("demo-siralama-farki.csv");
        Assert.True(r.Recommended.Metrics.SheetCount < r.Comparison.Metrics.SheetCount);
        Assert.True(r.Summary.SamePlacedPieces);
        Assert.True(r.Summary.SavingsPercent > 0);

        // Döndürme izni kapalı 900 × 600 sipariş iki yöntemde de raporlanır.
        foreach (var method in new[] { r.Comparison, r.Recommended })
        {
            var u = Assert.Single(method.Unplaced);
            Assert.Equal("DEMO-A-06", u.OrderNumber);
            Assert.Contains("döndürme izni kapalı", u.Reason);
        }
    }

    [Fact]
    public void Demo_2_both_methods_produce_identical_result()
    {
        var r = CalculateSample("demo-ayni-sonuc.csv");
        Assert.Equal(r.Comparison.Metrics, r.Recommended.Metrics);
        Assert.Equal(0m, r.Summary.SavingsPercent);
        Assert.Empty(r.Recommended.Unplaced);
    }

    [Fact]
    public void Savings_are_hidden_when_placed_piece_sets_differ()
    {
        var spec = new SheetSpec(100, 100, 0, 0);
        var a = SheetPlacer.Place([Piece(50, 50, order: "X", seq: 1)], spec);
        var b = SheetPlacer.Place([Piece(50, 50, order: "Y", seq: 2)], spec);

        var summary = PlanningService.Compare(a, b);
        Assert.False(summary.SamePlacedPieces);
        Assert.Null(summary.SavingsPercent);
        Assert.Contains("farklı parça kümelerini", summary.SavingsUnavailableReason);
    }

    [Fact]
    public void Calculation_is_rejected_for_invalid_csv_or_settings()
    {
        var bad = PlanWorkflow.Calculate("orderNumber,widthMm,heightMm,quantity,allowRotation\nA,0,10,1,true", DemoSettings);
        Assert.False(bad.Succeeded);
        Assert.Contains(bad.CsvErrors, e => e.RowNumber == 2);

        var badSettings = PlanWorkflow.Calculate("orderNumber,widthMm,heightMm,quantity,allowRotation\nA,10,10,1,true", new PlanSettings(100, 100, 50, 0));
        Assert.False(badSettings.Succeeded);
        Assert.Contains("Kenar payı çok büyük", Assert.Single(badSettings.SettingErrors).Message);
    }

    [Fact]
    public async Task Save_stores_settings_and_both_results()
    {
        var repo = new InMemoryRepo();
        var workflow = new PlanWorkflow(repo, TimeProvider.System);
        var csv = "orderNumber,widthMm,heightMm,quantity,allowRotation\nA,300,300,3,true";

        var empty = await workflow.SaveAsync("  ", csv, DemoSettings, default);
        Assert.False(empty.Succeeded);
        Assert.Contains(empty.SettingErrors, e => e.Field == "name");

        var saved = await workflow.SaveAsync(" Aralık planı ", csv, DemoSettings, default);
        Assert.True(saved.Succeeded);
        var stored = await repo.GetAsync(saved.Value!.Id, default);
        Assert.Equal("Aralık planı", stored!.Name);
        Assert.Equal(DemoSettings, stored.Settings);
        Assert.Equal(3, stored.Result.Comparison.Metrics.PlacedPieceCount);
        Assert.Equal(3, stored.Result.Recommended.Metrics.PlacedPieceCount);
    }

    private sealed class InMemoryRepo : ISavedPlanRepository
    {
        private readonly List<SavedPlan> _plans = [];

        public Task AddAsync(SavedPlan plan, CancellationToken ct)
        {
            _plans.Add(plan);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<SavedPlanSummary>> ListAsync(CancellationToken ct) => throw new NotSupportedException();

        public Task<SavedPlan?> GetAsync(Guid id, CancellationToken ct) => Task.FromResult(_plans.FirstOrDefault(p => p.Id == id));

        public Task<bool> DeleteAsync(Guid id, CancellationToken ct) => Task.FromResult(_plans.RemoveAll(p => p.Id == id) > 0);
    }
}
