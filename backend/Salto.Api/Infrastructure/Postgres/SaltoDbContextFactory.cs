using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Salto.Api.Infrastructure.Postgres;

public sealed class SaltoDbContextFactory : IDesignTimeDbContextFactory<SaltoDbContext>
{
    public SaltoDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Postgres");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Defina ConnectionStrings__Postgres para executar comandos do EF Core. " +
                "Exemplo: Host=localhost;Port=5432;Database=salto;Username=salto;Password=...");
        }

        var options = new DbContextOptionsBuilder<SaltoDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new SaltoDbContext(options);
    }
}
