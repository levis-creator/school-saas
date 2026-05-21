namespace Soma.Infrastructure.Storage;

public interface IStorageService
{
    // Returns the storage key that can later be passed to GetUrlAsync or
    // DeleteAsync. Keys follow the convention {type}/{schoolId}/... per §14.
    Task<string> UploadAsync(StorageUpload upload, CancellationToken ct = default);

    Task<bool> DeleteAsync(string key, CancellationToken ct = default);

    // Opens the stored object for reading, or null if the key doesn't exist.
    // Lets the API stream a file back through an authenticated endpoint (e.g.
    // student photos) instead of exposing a public/signed URL. Caller owns the
    // returned stream and must dispose it.
    Task<Stream?> OpenReadAsync(string key, CancellationToken ct = default);

    // Returns a public URL for non-sensitive files (e.g. logos). Sensitive files
    // (report cards, statements) must go through GetSignedUrlAsync.
    Task<string> GetPublicUrlAsync(string key, CancellationToken ct = default);

    Task<string> GetSignedUrlAsync(string key, TimeSpan ttl, CancellationToken ct = default);
}

public sealed record StorageUpload(
    string Key,
    Stream Content,
    string ContentType);
