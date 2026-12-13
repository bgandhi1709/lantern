namespace Lantern.Core.Models;

public sealed class MediaFile(Stream content, string contentType)
{
    public Stream Content { get; } = content;

    public string ContentType { get; } = contentType;
}
