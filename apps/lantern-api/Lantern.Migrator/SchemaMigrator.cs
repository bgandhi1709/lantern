using System.Diagnostics;
using System.Reflection;
using DbUp;
using DbUp.Engine;
using DbUp.Builder;
using DbUp.Helpers;
using Microsoft.Data.SqlClient;

namespace Lantern.Migrator;

public static class SchemaMigrator
{
    private const string SchemaFolder = ".Scripts.";

    private const string AzureFolder = ".Azure.";

    private const int WakeAttempts = 8;

    private const int DatabaseNotCurrentlyAvailable = 40613;

    private const int ConnectionTimedOut = -2;

    private static readonly TimeSpan WakePause = TimeSpan.FromSeconds(10);

    public static TimeSpan WakeDatabase(string connectionString)
    {
        var started = Stopwatch.GetTimestamp();
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                using var connection = new SqlConnection(connectionString);
                connection.Open();
                return Stopwatch.GetElapsedTime(started);
            }
            catch (SqlException exception) when (attempt < WakeAttempts && IsWaking(exception))
            {
                Console.WriteLine($"Database not awake yet (attempt {attempt} of {WakeAttempts}, SQL error {exception.Number})");
                Thread.Sleep(WakePause);
            }
            catch (SqlException exception) when (IsWaking(exception))
            {
                throw new InvalidOperationException($"Database did not wake after {WakeAttempts} attempts (SQL error {exception.Number}).");
            }
        }
    }

    private static bool IsWaking(SqlException exception) => exception.Number is DatabaseNotCurrentlyAvailable or ConnectionTimedOut;

    public static void Apply(string connectionString, bool logToConsole = false)
    {
        Run(
            DeployChanges.To.SqlDatabase(connectionString)
                .WithScriptsEmbeddedInAssembly(Assembly.GetExecutingAssembly(), name => name.Contains(SchemaFolder, StringComparison.Ordinal))
                .WithTransactionPerScript()
                .LogTo(logToConsole)
                .Build()
        );
    }

    public static void GrantAppIdentity(string connectionString, string identityName, Guid identityClientId, bool logToConsole = false)
    {
        Run(
            DeployChanges.To.SqlDatabase(connectionString)
                .WithScriptsEmbeddedInAssembly(Assembly.GetExecutingAssembly(), name => name.Contains(AzureFolder, StringComparison.Ordinal))
                .WithVariable("appIdentityName", identityName)
                .WithVariable("appIdentitySid", "0x" + Convert.ToHexString(identityClientId.ToByteArray()))
                .JournalTo(new NullJournal())
                .LogTo(logToConsole)
                .Build()
        );
    }

    private static UpgradeEngineBuilder LogTo(this UpgradeEngineBuilder builder, bool logToConsole) =>
        logToConsole ? builder.LogToConsole() : builder.LogToNowhere();

    private static void Run(UpgradeEngine engine)
    {
        var result = engine.PerformUpgrade();
        if (!result.Successful)
        {
            throw new InvalidOperationException($"The schema migration failed at {result.ErrorScript?.Name}.", result.Error);
        }
    }
}
