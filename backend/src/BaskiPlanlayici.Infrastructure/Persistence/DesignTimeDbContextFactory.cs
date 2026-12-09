using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BaskiPlanlayici.Infrastructure.Persistence;

/// <summary>"dotnet ef migrations add" için; veritabanına bağlanmaz.</summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<PlannerDbContext>
{
    public PlannerDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<PlannerDbContext>()
            .UseNpgsql("Host=localhost;Database=baski_planlayici")
            .Options);
}
