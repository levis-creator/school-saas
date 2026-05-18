namespace Soma.Common.Abstractions;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
