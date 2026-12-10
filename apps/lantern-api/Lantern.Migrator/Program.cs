using Lantern.Migrator;

var connectionString = Environment.GetEnvironmentVariable("Sql__ConnectionString")
    ?? throw new InvalidOperationException("Set Sql__ConnectionString to the database to migrate.");

Console.WriteLine($"First connection took {SchemaMigrator.TimeFirstConnection(connectionString).TotalSeconds:F1} s");
SchemaMigrator.Apply(connectionString, logToConsole: true);

if (Environment.GetEnvironmentVariable("Sql__AppIdentityName") is { Length: > 0 } identityName)
{
    var clientId = Guid.Parse(
        Environment.GetEnvironmentVariable("Sql__AppIdentityClientId")
            ?? throw new InvalidOperationException("Set Sql__AppIdentityClientId with Sql__AppIdentityName.")
    );
    SchemaMigrator.GrantAppIdentity(connectionString, identityName, clientId, logToConsole: true);
}
