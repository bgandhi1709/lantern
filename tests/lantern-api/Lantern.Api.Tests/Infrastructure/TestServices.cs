using Lantern.Core.Models;
using Lantern.Core.Service;
using Lantern.Core.Storage;
using Lantern.Repository;
using Mapster;
using MapsterMapper;

namespace Lantern.Api.Tests.Infrastructure;

internal static class TestServices
{
    public static readonly IJsonService Json = new JsonService();

    public static readonly ContentLayout Layout = ContentLayout.Load(Json);

    public static readonly IMapper Mapper = CreateMapper();

    public static ClassManifest ClassManifest(string text)
    {
        var manifest = Json.Deserialize<ClassManifest>(text);
        manifest.EnsureSchema(Layout.ClassManifestSchema);

        return manifest.EnsureChaptersMatchCounts();
    }

    private static Mapper CreateMapper()
    {
        var config = new TypeAdapterConfig();
        config.Apply(new RepositoryProfile());

        return new Mapper(config);
    }
}
