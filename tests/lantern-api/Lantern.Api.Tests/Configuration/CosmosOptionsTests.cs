using System.ComponentModel.DataAnnotations;
using Lantern.Core.Configuration;

namespace Lantern.Api.Tests.Configuration;

public sealed class CosmosOptionsTests
{
    [Theory]
    [InlineData("https://cosmos-lantern.documents.azure.com:443/", "lantern", "content", 30, 2000, true)]
    [InlineData("", "lantern", "content", 30, 2000, false)]
    [InlineData("https://cosmos-lantern.documents.azure.com:443/", "", "content", 30, 2000, false)]
    [InlineData("https://cosmos-lantern.documents.azure.com:443/", "lantern", "", 30, 2000, false)]
    [InlineData("https://cosmos-lantern.documents.azure.com:443/", "lantern", "content", 0, 2000, false)]
    [InlineData("https://cosmos-lantern.documents.azure.com:443/", "lantern", "content", 30, 0, false)]
    public void Validate_NeedsWhereTheContentIsAndHowMuchToKeep(string endpoint, string database, string container, int keptMinutes, int keptEntries, bool valid)
    {
        var options = new CosmosOptions
        {
            Endpoint = endpoint,
            Database = database,
            ContentContainer = container,
            ContentKeptMinutes = keptMinutes,
            ContentKeptEntries = keptEntries,
        };

        var isValid = Validator.TryValidateObject(options, new ValidationContext(options), null, validateAllProperties: true);

        Assert.Equal(valid, isValid);
    }

    [Fact]
    public void Key_IsEmptyUnlessSet_SoAzureSignsInWithTheManagedIdentity() => Assert.Equal(string.Empty, new CosmosOptions().Key);
}
