namespace Soma.Modules.Identity.Services;

// Loads the platform operator's profile (email, name) by user id. Lives in
// Soma.Modules.Identity so the controller can depend on it; the implementation
// is in Soma.Infrastructure where PlatformDbContext is available.
public interface IPlatformMeService
{
    Task<PlatformMeProfile?> GetProfileAsync(Guid userId, CancellationToken ct = default);
}

public sealed record PlatformMeProfile(string Email, string FirstName, string LastName);
