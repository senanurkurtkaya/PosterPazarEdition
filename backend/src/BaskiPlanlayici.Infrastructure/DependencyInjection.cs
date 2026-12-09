using BaskiPlanlayici.Application.Plans;
using BaskiPlanlayici.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BaskiPlanlayici.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<PlannerDbContext>(o => o.UseNpgsql(connectionString));
        services.AddScoped<ISavedPlanRepository, EfSavedPlanRepository>();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<PlanWorkflow>();
        return services;
    }
}
