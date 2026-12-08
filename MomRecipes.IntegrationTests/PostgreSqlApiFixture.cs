using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MomRecipes.Infrastructure.Persistence;
using Npgsql;
using Xunit;

namespace MomRecipes.IntegrationTests;

public sealed class PostgreSqlApiFixture : IAsyncLifetime
{
    private const string ConnectionStringVariable = "MOM_RECIPES_TEST_POSTGRES";
    private readonly WebApplicationFactory<Program> _factory;

    public PostgreSqlApiFixture()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionStringVariable);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"Set {ConnectionStringVariable} to a PostgreSQL connection string for a role with CREATEDB.");
        }

        var testDatabase = new NpgsqlConnectionStringBuilder(connectionString)
        {
            Database = $"mom_recipes_test_{Guid.NewGuid():N}",
            Pooling = false
        };

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:MomRecipes"] = testDatabase.ConnectionString }));
        });
    }

    public HttpClient CreateClient()
    {
        return _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
    }

    public async Task InitializeAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<MomRecipesDbContext>().Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        try
        {
            await using var scope = _factory.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<MomRecipesDbContext>().Database.EnsureDeletedAsync();
        }
        finally
        {
            await _factory.DisposeAsync();
        }
    }
}
