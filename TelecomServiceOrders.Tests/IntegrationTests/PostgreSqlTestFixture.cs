using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using TelecomServiceOrders.Api.Data;

namespace TelecomServiceOrders.Tests.IntegrationTests;

public class PostgreSqlTestFixture : IDisposable
{
    private readonly string _databaseName;
    private readonly string _adminConnectionString;

    public TestApiFactory Factory { get; }

    public HttpClient Client { get; }

    public PostgreSqlTestFixture()
    {
        _databaseName =
            $"telecom_test_{Guid.NewGuid():N}";

        var password =
            Environment.GetEnvironmentVariable(
                "TEST_POSTGRES_PASSWORD")
            ?? throw new InvalidOperationException(
                "Set TEST_POSTGRES_PASSWORD before running integration tests.");

        var connectionBuilder =
            new NpgsqlConnectionStringBuilder
            {
                Host = "localhost",
                Port = 5432,
                Username = "postgres",
                Password = password,
                Database = "postgres",
                Pooling = false
            };

        _adminConnectionString =
            connectionBuilder.ConnectionString;

        connectionBuilder.Database = _databaseName;

        Factory = new TestApiFactory(
            connectionBuilder.ConnectionString);

        try
        {
            using var scope =
                Factory.Services.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            if (context.Database.GetDbConnection().Database
                != _databaseName)
            {
                throw new InvalidOperationException(
                    "The integration test database is incorrect.");
            }

            context.Database.Migrate();

            Client = Factory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    BaseAddress = new Uri("https://localhost"),
                    AllowAutoRedirect = false
                });
        }
        catch
        {
            Factory.Dispose();
            DropTestDatabase();
            throw;
        }
    }

    public void Dispose()
    {
        Client.Dispose();
        Factory.Dispose();

        DropTestDatabase();
    }

    private void DropTestDatabase()
    {
        using var connection =
            new NpgsqlConnection(_adminConnectionString);

        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText =
            $"DROP DATABASE IF EXISTS \"{_databaseName}\" WITH (FORCE)";

        command.ExecuteNonQuery();
    }
}