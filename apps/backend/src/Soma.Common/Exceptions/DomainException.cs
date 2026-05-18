namespace Soma.Common.Exceptions;

public class DomainException : Exception
{
    public string Code { get; }

    public DomainException(string code, string message) : base(message)
    {
        Code = code;
    }

    // Subclasses override this to attach structured metadata that the
    // exception-handling middleware merges into the ProblemDetails extensions.
    // Defaults to empty so existing call sites are unaffected.
    public virtual IReadOnlyDictionary<string, object?> GetExtensions() =>
        EmptyExtensions;

    private static readonly IReadOnlyDictionary<string, object?> EmptyExtensions =
        new Dictionary<string, object?>(0);
}
