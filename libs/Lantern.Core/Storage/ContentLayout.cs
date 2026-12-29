using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Lantern.Core.Constants;
using Lantern.Core.Models;
using Lantern.Core.Service;

namespace Lantern.Core.Storage;

public sealed class ContentLayout
{
    private const string FileName = "content-layout.json";

    public required char Separator { get; init; }

    [Required]
    public required string RefinedFolderName { get; init; }

    [Required]
    public required string MasterManifestFolder { get; init; }

    [Required]
    public required string FileExtension { get; init; }

    [Required]
    public required string ClassManifestSchema { get; init; }

    [Required]
    public required string ClassDocumentPrefix { get; init; }

    [Required]
    public required string ChapterDocumentPrefix { get; init; }

    [Required]
    public required string PlanDocumentPrefix { get; init; }

    [Required]
    public required string CheckDocumentPrefix { get; init; }

    [Required]
    public required string PlansFolderName { get; init; }

    [Required]
    public required string QuestionIdMarker { get; init; }

    [Required]
    public required string VideoFileName { get; init; }

    [Required]
    public required string PosterFileName { get; init; }

    [Required]
    public required string VideoContentType { get; init; }

    [Required]
    public required string PosterContentType { get; init; }

    public required char ClassKeySeparator { get; init; }

    public string ClassKey(BoardType board, int classLevel) =>
        string.Create(CultureInfo.InvariantCulture, $"{board.ToString().ToLowerInvariant()}{ClassKeySeparator}{classLevel}");

    public string ClassDocumentId(string classKey) => ClassDocumentPrefix + classKey;

    public string ChapterDocumentId(string chapterId) => ChapterDocumentPrefix + chapterId;

    public string PlanDocumentId(string chapterId) => PlanDocumentPrefix + chapterId;

    public string CheckDocumentId(Guid checkId) => string.Create(CultureInfo.InvariantCulture, $"{CheckDocumentPrefix}{checkId}");

    public string QuestionId(string conceptId, int number) =>
        string.Create(CultureInfo.InvariantCulture, $"{conceptId}{QuestionIdMarker}{number}");

    public string ConceptMediaPath(ConceptMediaRef media) =>
        $"{PlansFolderName}{Separator}{media.BookId}{Separator}{media.ChapterId}{Separator}{media.ConceptId}{Separator}{MediaFiles[media.Media].FileName}";

    public string MediaContentType(ConceptMedia media) => MediaFiles[media].ContentType;

    private Dictionary<ConceptMedia, (string FileName, string ContentType)> MediaFiles =>
        new() { [ConceptMedia.Video] = (VideoFileName, VideoContentType), [ConceptMedia.Poster] = (PosterFileName, PosterContentType) };

    public string FamilyFolder(Guid familyId) => string.Create(CultureInfo.InvariantCulture, $"{familyId:D}{Separator}");

    public string ChildFolder(Guid familyId, Guid childId) => string.Create(CultureInfo.InvariantCulture, $"{FamilyFolder(familyId)}{childId:D}{Separator}");

    public string MasterClassManifest(int classLevel) =>
        string.Create(CultureInfo.InvariantCulture, $"{MasterManifestFolder}{Separator}class-{classLevel}{FileExtension}");

    public string RefinedFolder(string book) => $"{RefinedFolderName}{Separator}{book}{Separator}";

    public static ContentLayout Load(IJsonService json)
    {
        ArgumentNullException.ThrowIfNull(json);

        using var file =
            typeof(ContentLayout).Assembly.GetManifestResourceStream(FileName)
            ?? throw new InvalidOperationException($"{FileName} is not embedded in {typeof(ContentLayout).Assembly.GetName().Name}.");

        using var reader = new StreamReader(file);

        return Read(json, reader.ReadToEnd());
    }

    internal static ContentLayout Read(IJsonService json, string text)
    {
        var layout = json.Deserialize<ContentLayout>(text) ?? throw new InvalidOperationException($"{FileName} is empty.");
        Validator.ValidateObject(layout, new ValidationContext(layout), validateAllProperties: true);

        return layout;
    }
}
