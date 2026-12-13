namespace Lantern.Core.Models;

public sealed class MediaFile(BinaryData content, string contentType)
{
    public BinaryData Content { get; } = content;

    public string ContentType { get; } = contentType;
}
