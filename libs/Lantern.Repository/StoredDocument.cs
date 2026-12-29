namespace Lantern.Repository;

internal sealed class StoredDocument<T>(T document, string etag)
{
    public T Document { get; } = document;

    public string ETag { get; } = etag;
}
