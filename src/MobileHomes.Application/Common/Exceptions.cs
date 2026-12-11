namespace MobileHomes.Application.Common;

/// <summary>Base for errors the API turns into ProblemDetails. <see cref="Code"/> is translated by the UI.</summary>
public abstract class AppException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

public sealed class NotFoundException(string code, string message) : AppException(code, message);

public sealed class ConflictException(string code, string message) : AppException(code, message);

/// <summary>The user is logged in but may not do this (403).</summary>
public sealed class ForbiddenException(string code, string message) : AppException(code, message);

public sealed class ValidationException(string code, string message) : AppException(code, message);
