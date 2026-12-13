using System.Globalization;
using DbUp;
using DbUp.Engine.Output;
using Lantern.Migrator;
using Microsoft.Data.SqlClient;

namespace Lantern.Api.Tests.Infrastructure;

public sealed class SqlFixture : IAsyncLifetime, IDisposable
{
    private const string Password = "Lantern-test-1";

    private readonly string name = $"lantern-sql-test-{Guid.NewGuid():N}";

    private string serverConnectionString = string.Empty;

    public string ConnectionString { get; private set; } = string.Empty;

    public async ValueTask InitializeAsync()
    {
        var port = LocalStack.FreeTcpPort();
        serverConnectionString = string.Create(
            CultureInfo.InvariantCulture,
            $"Server=127.0.0.1,{port};User Id=sa;Password={Password};Encrypt=True;TrustServerCertificate=True"
        );

        await LocalStack.DockerAsync(
            "run", "-d", "--rm", "--name", name,
            "-e", "ACCEPT_EULA=Y", "-e", $"MSSQL_SA_PASSWORD={Password}", "-e", "MSSQL_PID=Developer",
            "-p", $"127.0.0.1:{port}:1433",
            LocalStack.Image("mcr.microsoft.com/mssql/")
        );

        await WaitUntilReadyAsync();
        ConnectionString = CreateDatabase();
    }

    public string CreateDatabase()
    {
        var connectionString = EmptyDatabase();
        SchemaMigrator.Apply(connectionString);

        return connectionString;
    }

    public string EmptyDatabase()
    {
        var connectionString = new SqlConnectionStringBuilder(serverConnectionString) { InitialCatalog = $"lantern_{Guid.NewGuid():N}" }.ConnectionString;
        EnsureDatabase.For.SqlDatabase(connectionString, new NoOpUpgradeLog());

        return connectionString;
    }

    public ValueTask DisposeAsync()
    {
        Dispose();
        return ValueTask.CompletedTask;
    }

    public void Dispose() => LocalStack.RemoveContainer(name);

    private async Task WaitUntilReadyAsync()
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(90);

        while (true)
        {
            try
            {
                await using var connection = new SqlConnection(serverConnectionString);
                await connection.OpenAsync();

                return;
            }
            catch (SqlException) when (DateTimeOffset.UtcNow < deadline)
            {
                await Task.Delay(500);
            }
        }
    }
}
