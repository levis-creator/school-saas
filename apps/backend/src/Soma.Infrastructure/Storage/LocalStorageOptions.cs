namespace Soma.Infrastructure.Storage;

public sealed class LocalStorageOptions
{
    // Filesystem root for stored files. Defaults to ./storage relative to the
    // host's working directory.
    public string RootDirectory { get; init; } = "storage";

    // Base URL fragment used to construct public URLs returned by the service.
    // In dev this points at a Kestrel static-files endpoint or an Nginx mount.
    public string PublicBaseUrl { get; init; } = "/files";
}
