using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace LogisticsAI.Api;

public sealed class ApiErrors : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception error, CancellationToken token)
    {
        if (error is WorkflowError workflow)
        {
            await Results.Problem(statusCode: workflow.Status, detail: workflow.Message).ExecuteAsync(context);
            return true;
        }
        var message = error switch
        {
            DbUpdateConcurrencyException => "This record changed. Refresh and try again.",
            _ when error.GetBaseException() is SqlException { Number: 2601 or 2627 } =>
                "A unique value is already in use or a resource was just assigned. Refresh and try again.",
            _ when error.GetBaseException() is SqlException { Number: 1205 } =>
                "Another operation used these records. Refresh and try again.",
            _ => null
        };
        if (message is null) return false;
        await Results.Problem(statusCode: 409, detail: message).ExecuteAsync(context);
        return true;
    }
}
