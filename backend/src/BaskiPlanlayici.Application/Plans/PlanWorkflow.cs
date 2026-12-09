using BaskiPlanlayici.Application.Orders;
using BaskiPlanlayici.Application.Planning;

namespace BaskiPlanlayici.Application.Plans;

/// <summary>Kullanım senaryoları: CSV + ayarlar → hesaplama; hesaplama + ad → kayıt.</summary>
public sealed class PlanWorkflow(ISavedPlanRepository repository, TimeProvider clock)
{
    public const int MaxNameLength = 120;

    public static PlanOutcome<PlanCalculationDto> Calculate(string csvContent, PlanSettings settings)
    {
        var parse = OrderCsvParser.Parse(csvContent);
        var settingErrors = settings.Validate();
        if (!parse.IsValid || settingErrors.Count > 0)
        {
            return PlanOutcome<PlanCalculationDto>.Invalid(parse.Errors, settingErrors);
        }

        return PlanOutcome<PlanCalculationDto>.Ok(PlanningService.Calculate(settings, parse.Orders));
    }

    public async Task<PlanOutcome<SavedPlan>> SaveAsync(string name, string csvContent, PlanSettings settings, CancellationToken ct)
    {
        var trimmed = (name ?? string.Empty).Trim();
        var nameErrors = new List<FieldError>();
        if (trimmed.Length == 0)
        {
            nameErrors.Add(new FieldError("name", "Plan adı boş olamaz."));
        }
        else if (trimmed.Length > MaxNameLength)
        {
            nameErrors.Add(new FieldError("name", $"Plan adı en fazla {MaxNameLength} karakter olabilir."));
        }

        var parse = OrderCsvParser.Parse(csvContent);
        var settingErrors = settings.Validate().Concat(nameErrors).ToList();
        if (!parse.IsValid || settingErrors.Count > 0)
        {
            return PlanOutcome<SavedPlan>.Invalid(parse.Errors, settingErrors);
        }

        // Sonuç sunucuda yeniden hesaplanır; algoritma deterministik olduğu için ekranda görülenle aynıdır.
        var result = PlanningService.Calculate(settings, parse.Orders);
        var plan = new SavedPlan(Guid.NewGuid(), trimmed, clock.GetUtcNow(), settings, csvContent, parse.Orders, result);
        await repository.AddAsync(plan, ct);
        return PlanOutcome<SavedPlan>.Ok(plan);
    }
}

public sealed record PlanOutcome<T>(T? Value, IReadOnlyList<CsvRowError> CsvErrors, IReadOnlyList<FieldError> SettingErrors)
{
    public bool Succeeded => Value is not null;

    public static PlanOutcome<T> Ok(T value) => new(value, [], []);

    public static PlanOutcome<T> Invalid(IReadOnlyList<CsvRowError> csv, IReadOnlyList<FieldError> settings) => new(default, csv, settings);
}
