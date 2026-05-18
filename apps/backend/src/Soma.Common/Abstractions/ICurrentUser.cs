namespace Soma.Common.Abstractions;

public interface ICurrentUser
{
    Guid Id { get; }
    string? Email { get; }
    string? RoleSlug { get; }
    bool IsAuthenticated { get; }
    IReadOnlyList<string> Permissions { get; }
    IReadOnlyList<string> Features { get; }
}
