using Lantern.Api.Tests.Infrastructure;

namespace Lantern.Functions.Tests.Infrastructure;

[CollectionDefinition(Name)]
public sealed class FunctionsCollection : ICollectionFixture<AzuriteFixture>, ICollectionFixture<SqlFixture>
{
    public const string Name = "functions";
}
