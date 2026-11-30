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

    private char ClassKeySeparator { get; } = '-';

    public string ClassKey(BoardType board, int classLevel) =>
        string.Create(CultureInfo.InvariantCulture, $"{board.ToString().ToLowerInvariant()}{ClassKeySeparator}{classLevel}");

    public string ClassDocumentId(string classKey) => ClassDocumentPrefix + classKey;

    public string FamilyFolder(Guid familyId) => string.Create(CultureInfo.InvariantCulture, $"{familyId:D}{Separator}");

    public string ChildFolder(Guid familyId, Guid childId) => string.Create(CultureInfo.InvariantCulture, $"{FamilyFolder(familyId)}{childId:D}{Separator}");

    public string MasterClassManifest(int classLevel) =>
        string.Create(CultureInfo.InvariantCulture, $"{MasterManifestFolder}{Separator}class-{classLevel}{FileExtension}");

    public string RefinedFolder(string book) => $"{RefinedFolderName}{Separator}{book}{Separator}";
}
