using Microsoft.AspNetCore.Diagnostics;
using SoilReport.Application;

namespace SoilReport.Api.Infrastructure;

/// <summary>Maps request validation failures to an RFC 7807 400 with per-field errors.</summary>
public sealed class ValidationExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not RequestValidationException validation) return false;

        await Results.ValidationProblem(validation.Errors.ToDictionary(e => e.Key, e => e.Value))
            .ExecuteAsync(context);
        return true;
    }
}
