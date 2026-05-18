using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace Soma.Infrastructure.Persistence;

public sealed class SomaMigrationsDbContextFactory : IDesignTimeDbContextFactory<SomaDbContext>
{
    public SomaDbContext CreateDbContext(string[] args)
    {
        var config = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var conn = config.GetConnectionString("SomaMigrations")
            ?? config.GetConnectionString("Soma")
            ?? "Host=localhost;Port=5432;Database=soma;Username=soma_admin;Password=soma_admin_pw";

        var opts = new DbContextOptionsBuilder<SomaDbContext>()
            .UseNpgsql(conn, npg => npg.MigrationsAssembly(typeof(SomaDbContext).Assembly.GetName().Name))
            .UseSnakeCaseNamingConvention()
            .Options;

        return new SomaDbContext(opts);
    }
}
