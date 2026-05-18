namespace Soma.Infrastructure.Auth.Permissions;

public interface IPermissionResolver
{
    Task<ResolvedPermissions> ResolveAsync(Guid userId, Guid schoolId, CancellationToken ct = default);
}
