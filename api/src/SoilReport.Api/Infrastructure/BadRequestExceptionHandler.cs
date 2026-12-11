using Microsoft.AspNetCore.Diagnostics;

namespace SoilReport.Api.Infrastructure;

/// <summary>Malformed bodies (bad JSON, wrong types) become a 400 ProblemDetails instead of a 500.</summary>
public sealed class BadRequestExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not BadHttpRequestException bad) return false;

        await Results.Problem(title: "The request body could not be read.", detail: "Send valid JSON matching the documented contract.", statusCode: bad.StatusCode)
            .ExecuteAsync(context);
        return true;
    }
}
