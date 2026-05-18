namespace Soma.Common.Abstractions;

public interface ITenantScoped
{
    Guid SchoolId { get; }
}
