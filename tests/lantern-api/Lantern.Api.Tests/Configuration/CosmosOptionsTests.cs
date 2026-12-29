using System.ComponentModel.DataAnnotations;
using Lantern.Core.Configuration;

namespace Lantern.Api.Tests.Configuration;

public sealed class CosmosOptionsTests
{
    [Theory]
    [InlineData("https://cosmos-lantern.documents.azure.com:443/", "lantern", "content", "checks", 30, 2000, true)]
    [InlineData("", "lantern", "content", "checks", 30, 2000, false)]
    [InlineData("https://cosmos-lantern.documents.azure.com:443/", "", "content", "checks", 30, 2000, false)]
    [InlineData("https://cosmos-lantern.documents.azure.com:443/", "lantern", "", "checks", 30, 2000, false)]
    [InlineData("https://cosmos-lantern.documents.azure.com:443/", "lantern", "content", "", 30, 2000, false)]
    [InlineData("https://cosmos-lantern.documents.azure.com:443/", "lantern", "content", "checks", 0, 2000, false)]
    [InlineData("https://cosmos-lantern.documents.azure.com:443/", "lantern", "content", "checks", 30, 0, false)]
    public void Validate_NeedsWhereTheContentAndChecksAreAndHowMuchToKeep(string endpoint, string database, string container, string checks, int keptMinutes, int keptEntries, bool valid)
    {
        var options = new CosmosOptions
        {
            Endpoint = endpoint,
            Database = database,
            ContentContainer = container,
            ChecksContainer = checks,
            ContentKeptMinutes = keptMinutes,
            ContentKeptEntries = keptEntries,
        };

        var isValid = Validator.TryValidateObject(options, new ValidationContext(options), null, validateAllProperties: true);

        Assert.Equal(valid, isValid);
    }

    [Fact]
    public void Key_IsEmptyUnlessSet_SoAzureSignsInWithTheManagedIdentity() => Assert.Equal(string.Empty, new CosmosOptions().Key);
}
