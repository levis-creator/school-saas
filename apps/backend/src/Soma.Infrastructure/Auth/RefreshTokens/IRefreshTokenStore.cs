namespace Soma.Infrastructure.Auth.RefreshTokens;

public interface IRefreshTokenStore
{
    Task<string> IssueAsync(Guid userId, Guid schoolId, CancellationToken ct = default);

    Task<RefreshTokenValidation?> ValidateAsync(string rawToken, CancellationToken ct = default);

    Task RevokeAsync(string rawToken, CancellationToken ct = default);

    Task<string> RotateAsync(string oldRawToken, CancellationToken ct = default);

    Task RevokeAllForUserAsync(Guid userId, Guid schoolId, CancellationToken ct = default);
}
