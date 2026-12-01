using Lantern.Core.Constants;
using Lantern.Core.Storage;

namespace Lantern.Api.Tests.Storage;

// The names are the contract with the content in the Board containers and with what is already stored, so they are written out here as literals: a test
// that read them from the class under test would agree with any change.
public sealed class ContentLayoutTests
{
    private static readonly Guid Family = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Child = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private readonly ContentLayout layout = new();

    [Fact]
    public void TheSchemaId_IsTheOneTheBuildWrites()
    {
        Assert.Equal("class-manifest-v1", layout.ClassManifestSchema);
    }

    [Theory]
    [InlineData(BoardType.Cbse, 3, "cbse-3", "class:cbse-3")]
    [InlineData(BoardType.Ssc, 5, "ssc-5", "class:ssc-5")]
    [InlineData(BoardType.Cbse, 10, "cbse-10", "class:cbse-10")]
    public void ClassDocument_IsKeyedByBoardAndClass_AsTheLoaderWritesIt(BoardType board, int classLevel, string classKey, string id)
    {
        Assert.Equal(classKey, layout.ClassKey(board, classLevel));
        Assert.Equal(id, layout.ClassDocumentId(classKey));
    }

    [Fact]
    public void WorkspacePaths_NestFamilyAndChild()
    {
        Assert.Equal("11111111-1111-1111-1111-111111111111/", layout.FamilyFolder(Family));
        Assert.Equal("11111111-1111-1111-1111-111111111111/22222222-2222-2222-2222-222222222222/", layout.ChildFolder(Family, Child));
    }

    [Fact]
    public void MasterPaths_FollowTheBoardLayoutTheBuildWrites()
    {
        Assert.Equal("manifest/class-7.json", layout.MasterClassManifest(7));
        Assert.Equal("refined/cesa1/", layout.RefinedFolder("cesa1"));
    }
}
