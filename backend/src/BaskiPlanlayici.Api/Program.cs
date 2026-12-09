using System.Text;
using BaskiPlanlayici.Api;
using BaskiPlanlayici.Application.Orders;
using BaskiPlanlayici.Application.Planning;
using BaskiPlanlayici.Application.Plans;
using BaskiPlanlayici.Infrastructure;
using BaskiPlanlayici.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Planner")
    ?? throw new InvalidOperationException("ConnectionStrings:Planner ayarı eksik.");
builder.Services.AddInfrastructure(connectionString);
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? ["http://localhost:3000"])
        .AllowAnyHeader()
        .AllowAnyMethod()));

var app = builder.Build();

app.UseTurkishErrors();
app.UseCors();

// Tek kullanıcılı yerel uygulama: şema açılışta güncellenir.
if (app.Configuration.GetValue("Database:MigrateOnStartup", true))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<PlannerDbContext>().Database.MigrateAsync();
}

var api = app.MapGroup("/api");

api.MapGet("/health", () => Results.Ok(new { status = "ok" }));

api.MapGet("/samples", () => SampleCatalog.All);

api.MapGet("/samples/{id}", (string id) =>
{
    var sample = SampleCatalog.All.FirstOrDefault(s => s.Id == id);
    if (sample is null)
    {
        return Results.NotFound(new { message = "Örnek bulunamadı." });
    }

    var bytes = File.ReadAllBytes(SampleCatalog.PathFor(sample));
    return Results.File(bytes, "text/csv; charset=utf-8", sample.FileName);
});

api.MapGet("/template.csv", () =>
    Results.File(Encoding.UTF8.GetBytes(OrderCsvParser.TemplateCsv), "text/csv; charset=utf-8", "siparis-sablonu.csv"));

api.MapPost("/orders/parse", (CsvRequest request) =>
{
    var result = OrderCsvParser.Parse(request.CsvContent);
    return Results.Ok(new { orders = result.Orders, errors = result.Errors, totalPieces = result.TotalPieces, isValid = result.IsValid });
});

api.MapPost("/plans/calculate", (CalculateRequest request) =>
{
    var outcome = PlanWorkflow.Calculate(request.CsvContent, request.Settings);
    return outcome.Succeeded ? Results.Ok(outcome.Value) : ValidationFailed(outcome);
});

api.MapGet("/plans", async (ISavedPlanRepository repo, CancellationToken ct) => Results.Ok(await repo.ListAsync(ct)));

api.MapGet("/plans/{id:guid}", async (Guid id, ISavedPlanRepository repo, CancellationToken ct) =>
    await repo.GetAsync(id, ct) is { } plan
        ? Results.Ok(plan)
        : Results.NotFound(new { message = "Plan bulunamadı. Silinmiş olabilir." }));

api.MapPost("/plans", async (SaveRequest request, PlanWorkflow workflow, CancellationToken ct) =>
{
    var outcome = await workflow.SaveAsync(request.Name, request.CsvContent, request.Settings, ct);
    return outcome.Succeeded ? Results.Created($"/api/plans/{outcome.Value!.Id}", outcome.Value) : ValidationFailed(outcome);
});

api.MapDelete("/plans/{id:guid}", async (Guid id, ISavedPlanRepository repo, CancellationToken ct) =>
    await repo.DeleteAsync(id, ct) ? Results.NoContent() : Results.NotFound(new { message = "Plan bulunamadı." }));

app.Run();

static IResult ValidationFailed<T>(PlanOutcome<T> outcome) =>
    Results.BadRequest(new
    {
        message = "Plan oluşturulamadı. Lütfen hatalı alanları düzeltin.",
        csvErrors = outcome.CsvErrors,
        settingErrors = outcome.SettingErrors,
    });

public sealed record CsvRequest(string CsvContent);

public sealed record CalculateRequest(string CsvContent, PlanSettings Settings);

public sealed record SaveRequest(string Name, string CsvContent, PlanSettings Settings);

public partial class Program;
