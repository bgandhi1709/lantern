using Lantern.Api.Tests.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace Lantern.Api.Tests.Configuration;

[Collection(ApiCollection.Name)]
public sealed class CatalogStartupTests(AzuriteFixture azurite, SqlFixture sql) : IDisposable
{
    private readonly LanternApiFactory factory = new(azurite.ConnectionString, sql.ConnectionString);

    [Theory]
    [InlineData("Cosmos:Endpoint", "")]
    [InlineData("Cosmos:Database", "")]
    [InlineData("Cosmos:ContentContainer", "")]
    [InlineData("Cosmos:ChecksContainer", "")]
    [InlineData("Cosmos:ContentKeptMinutes", "0")]
    [InlineData("Cosmos:ContentKeptEntries", "0")]
    public void Start_WithoutWhereTheBoardContentIsOrHowMuchToKeep_Stops(string setting, string value)
    {
        using var broken = factory.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection([new(setting, value)]))
        );

        Assert.Throws<OptionsValidationException>(() => broken.CreateClient());
    }

    public void Dispose() => factory.Dispose();
}
