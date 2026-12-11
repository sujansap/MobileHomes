using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MobileHomes.Application.Common;
using MobileHomes.Domain.Common;

namespace MobileHomes.Api;

/// <summary>
/// Turns domain and application errors into ProblemDetails with a <c>code</c> extension
/// that the frontend translates. Anything else stays a 500 without details.
/// </summary>
internal sealed class AppExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        (int Status, string Code)? mapped = exception switch
        {
            NotFoundException e => (StatusCodes.Status404NotFound, e.Code),
            ConflictException e => (StatusCodes.Status409Conflict, e.Code),
            ForbiddenException e => (StatusCodes.Status403Forbidden, e.Code),
            ValidationException e => (StatusCodes.Status400BadRequest, e.Code),
            DomainException e => (StatusCodes.Status400BadRequest, e.Code),
            BadHttpRequestException => (StatusCodes.Status400BadRequest, "request.invalid"),
            _ => null,
        };

        if (mapped is not { } m)
        {
            return false;
        }

        context.Response.StatusCode = m.Status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = m.Status,
                Title = exception.Message,
                Extensions = { ["code"] = m.Code },
            },
        });
    }
}
