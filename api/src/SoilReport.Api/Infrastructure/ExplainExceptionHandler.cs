using Microsoft.AspNetCore.Diagnostics;
using SoilReport.Application;

namespace SoilReport.Api.Infrastructure;

/// <summary>Maps the two expected explain failures to ProblemDetails: no key is a 503, a summary with an invented number is a 502.</summary>
public sealed class ExplainExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var problem = exception switch
        {
            ExplainerNotConfiguredException => Results.Problem(title: exception.Message, statusCode: StatusCodes.Status503ServiceUnavailable),
            SummaryNumberCheckException => Results.Problem(
                title: exception.Message,
                detail: "The model stated a number that is not in the report, so the summary was discarded.",
                statusCode: StatusCodes.Status502BadGateway),
            _ => null,
        };
        if (problem is null) return false;

        await problem.ExecuteAsync(context);
        return true;
    }
}
