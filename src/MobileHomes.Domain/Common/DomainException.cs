namespace MobileHomes.Domain.Common;

/// <summary>
/// A business rule was violated. <see cref="Code"/> is a stable identifier the UI
/// translates; the message is for logs and developers.
/// </summary>
public sealed class DomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
