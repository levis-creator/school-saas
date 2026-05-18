namespace Soma.Common.Exceptions;

public sealed class NotFoundException : DomainException
{
    public NotFoundException(string resource, object id)
        : base("not_found", $"{resource} with id '{id}' was not found.")
    {
    }
}
