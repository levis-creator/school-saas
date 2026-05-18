namespace Soma.Common.Exceptions;

public class ConflictException : DomainException
{
    public ConflictException(string message) : base("conflict", message)
    {
    }

    // Subclasses (TierCapacityExceededException, etc.) reuse the 409 mapping
    // but carry a more specific machine-readable code.
    protected ConflictException(string code, string message) : base(code, message)
    {
    }
}
