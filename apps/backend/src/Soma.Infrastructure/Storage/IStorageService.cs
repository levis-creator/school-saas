namespace Soma.Infrastructure.Storage;

public interface IStorageService
{
    // Returns the storage key that can later be passed to GetUrlAsync or
    // DeleteAsync. Keys follow the convention {type}/{schoolId}/... per §14.
    Task<string> UploadAsync(StorageUpload upload, CancellationToken ct = default);

    Task<bool> DeleteAsync(string key, CancellationToken ct = default);

    // Returns a public URL for non-sensitive files (e.g. logos). Sensitive files
    // (report cards, statements) must go through GetSignedUrlAsync.
    Task<string> GetPublicUrlAsync(string key, CancellationToken ct = default);

    Task<string> GetSignedUrlAsync(string key, TimeSpan ttl, CancellationToken ct = default);
}

public sealed record StorageUpload(
    string Key,
    Stream Content,
    string ContentType);
