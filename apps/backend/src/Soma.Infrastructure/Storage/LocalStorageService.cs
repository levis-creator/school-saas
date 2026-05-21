using Microsoft.Extensions.Options;

namespace Soma.Infrastructure.Storage;

// Dev/test storage backed by the local filesystem. R2 implementation is
// deferred to Phase 16 (production deploy) per YAGNI — the contract is
// stable and consumers code against IStorageService.
public sealed class LocalStorageService : IStorageService
{
    private readonly LocalStorageOptions _options;

    public LocalStorageService(IOptions<LocalStorageOptions> options)
    {
        _options = options.Value;
    }

    public async Task<string> UploadAsync(StorageUpload upload, CancellationToken ct = default)
    {
        var fullPath = ResolvePath(upload.Key);
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var fs = File.Create(fullPath);
        await upload.Content.CopyToAsync(fs, ct);
        return upload.Key;
    }

    public Task<bool> DeleteAsync(string key, CancellationToken ct = default)
    {
        var fullPath = ResolvePath(key);
        if (!File.Exists(fullPath))
        {
            return Task.FromResult(false);
        }
        File.Delete(fullPath);
        return Task.FromResult(true);
    }

    public Task<Stream?> OpenReadAsync(string key, CancellationToken ct = default)
    {
        var fullPath = ResolvePath(key);
        if (!File.Exists(fullPath))
        {
            return Task.FromResult<Stream?>(null);
        }
        return Task.FromResult<Stream?>(File.OpenRead(fullPath));
    }

    public Task<string> GetPublicUrlAsync(string key, CancellationToken ct = default) =>
        Task.FromResult($"{_options.PublicBaseUrl.TrimEnd('/')}/{key}");

    public Task<string> GetSignedUrlAsync(string key, TimeSpan ttl, CancellationToken ct = default) =>
        // Local storage has no signing — return the same URL. R2 will sign properly.
        GetPublicUrlAsync(key, ct);

    private string ResolvePath(string key)
    {
        if (Path.IsPathRooted(key) || key.Contains(".."))
        {
            throw new InvalidOperationException("Storage keys must be relative and may not contain '..'.");
        }
        return Path.Combine(_options.RootDirectory, key);
    }
}
