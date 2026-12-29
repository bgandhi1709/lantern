using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Nodes;
using Lantern.Api.Tests.Architecture;
using Lantern.Api.Tests.Infrastructure;
using Lantern.Core.Constants;
using Lantern.Core.Models;
using Lantern.Core.Storage;

namespace Lantern.Api.Tests.Storage;

// The names are the contract with the content in the Board containers and with what is already stored, so they are written out here as literals: a test
// that read them from the class under test would agree with any change.
public sealed class ContentLayoutTests
{
    private static readonly Guid Family = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Child = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private readonly ContentLayout layout = TestServices.Layout;

    [Fact]
    public void ALayoutFileMissingAName_IsRefused()
    {
        Assert.Throws<JsonException>(() => ContentLayout.Read(TestServices.Json, """{ "separator": "/" }"""));
    }

    [Fact]
    public void ALayoutFileWithAnEmptyName_IsRefused()
    {
        var names = JsonNode.Parse(File.ReadAllText(Path.Combine(LanternAssemblies.RepositoryRoot.FullName, "libs", "Lantern.Core", "Storage", "content-layout.json")))!;
        names["plansFolderName"] = string.Empty;
        Assert.Throws<ValidationException>(() => ContentLayout.Read(TestServices.Json, names.ToJsonString()));
    }

    [Fact]
    public void CheckDocument_IsKeyedByItsCheckId()
    {
        Assert.Equal("check:0b2f7c1e-5d4a-4c3b-9e8f-1a2b3c4d5e6f", layout.CheckDocumentId(Guid.Parse("0b2f7c1e-5d4a-4c3b-9e8f-1a2b3c4d5e6f")));
    }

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

    [Fact]
    public void PlanAndChapterDocuments_AreKeyedByTheChapter_AsTheLoaderWritesThem()
    {
        Assert.Equal("plan:jemh101", layout.PlanDocumentId("jemh101"));
        Assert.Equal("chapter:jemh101", layout.ChapterDocumentId("jemh101"));
    }

    [Fact]
    public void AQuestionId_IsTheConceptAndItsQaNumberFromOne()
    {
        Assert.Equal("jemh101-c2-q3", layout.QuestionId("jemh101-c2", 3));
    }

    [Theory]
    [InlineData(ConceptMedia.Video, "plans/jemh1/jemh101/jemh101-c1/video.mp4", "video/mp4")]
    [InlineData(ConceptMedia.Poster, "plans/jemh1/jemh101/jemh101-c1/poster.webp", "image/webp")]
    public void ConceptMedia_SitsUnderItsBookChapterAndConcept(ConceptMedia media, string path, string contentType)
    {
        Assert.Equal(path, layout.ConceptMediaPath(new ConceptMediaRef(BoardType.Cbse, "jemh1", "jemh101", "jemh101-c1", media)));
        Assert.Equal(contentType, layout.MediaContentType(media));
    }
}
