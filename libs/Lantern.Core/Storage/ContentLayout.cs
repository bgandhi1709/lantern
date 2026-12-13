using System.Globalization;
using Lantern.Core.Constants;

namespace Lantern.Core.Storage;

public sealed class ContentLayout
{
    public char Separator { get; } = '/';

    public string RefinedFolderName { get; } = "refined";

    public string MasterManifestFolder { get; } = "manifest";

    public string FileExtension { get; } = ".json";

    public string ClassManifestSchema { get; } = "class-manifest-v1";

    public string ClassDocumentPrefix { get; } = "class:";

    public string ChapterDocumentPrefix { get; } = "chapter:";

    public string PlanDocumentPrefix { get; } = "plan:";

    public string PlansFolderName { get; } = "plans";

    public string QuestionIdMarker { get; } = "-q";

    public string VideoFileName { get; } = "video.mp4";

    public string PosterFileName { get; } = "poster.webp";

    public string VideoContentType { get; } = "video/mp4";

    public string PosterContentType { get; } = "image/webp";

    private char ClassKeySeparator { get; } = '-';

    public string ClassKey(BoardType board, int classLevel) =>
        string.Create(CultureInfo.InvariantCulture, $"{board.ToString().ToLowerInvariant()}{ClassKeySeparator}{classLevel}");

    public string ClassDocumentId(string classKey) => ClassDocumentPrefix + classKey;

    public string ChapterDocumentId(string chapterId) => ChapterDocumentPrefix + chapterId;

    public string PlanDocumentId(string chapterId) => PlanDocumentPrefix + chapterId;

    public string QuestionId(string conceptId, int number) =>
        string.Create(CultureInfo.InvariantCulture, $"{conceptId}{QuestionIdMarker}{number}");

    public string ConceptMediaPath(string bookId, string chapterId, string conceptId, ConceptMedia media) =>
        $"{PlansFolderName}{Separator}{bookId}{Separator}{chapterId}{Separator}{conceptId}{Separator}{MediaFileName(media)}";

    public string MediaFileName(ConceptMedia media) =>
        media switch
        {
            ConceptMedia.Video => VideoFileName,
            ConceptMedia.Poster => PosterFileName,
            _ => throw new ArgumentOutOfRangeException(nameof(media)),
        };

    public string MediaContentType(ConceptMedia media) =>
        media switch
        {
            ConceptMedia.Video => VideoContentType,
            ConceptMedia.Poster => PosterContentType,
            _ => throw new ArgumentOutOfRangeException(nameof(media)),
        };

    public string FamilyFolder(Guid familyId) => string.Create(CultureInfo.InvariantCulture, $"{familyId:D}{Separator}");

    public string ChildFolder(Guid familyId, Guid childId) => string.Create(CultureInfo.InvariantCulture, $"{FamilyFolder(familyId)}{childId:D}{Separator}");

    public string MasterClassManifest(int classLevel) =>
        string.Create(CultureInfo.InvariantCulture, $"{MasterManifestFolder}{Separator}class-{classLevel}{FileExtension}");

    public string RefinedFolder(string book) => $"{RefinedFolderName}{Separator}{book}{Separator}";
}
