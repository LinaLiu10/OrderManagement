using Microsoft.AspNetCore.Diagnostics;
using OrderManagement.Application;

namespace OrderManagement.Web.Controllers.Api;

internal static class ApiExceptionHandler
{
    public static Task WriteAsync(HttpContext context)
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        IResult result = exception switch
        {
            ProductNotFoundException missing => Results.Problem(missing.Message, statusCode: StatusCodes.Status404NotFound),
            BusinessRuleException { Kind: BusinessRuleKind.NotFound } rule =>
                Results.Problem(rule.Message, statusCode: StatusCodes.Status404NotFound),
            BusinessRuleException { Kind: BusinessRuleKind.Conflict } rule =>
                Results.Problem(rule.Message, statusCode: StatusCodes.Status409Conflict),
            BusinessRuleException rule => Results.ValidationProblem(
                new Dictionary<string, string[]> { [rule.Field ?? ""] = new[] { rule.Message } }),
            _ => Results.Problem("系統暫時無法處理請求，請稍後再試。", statusCode: StatusCodes.Status500InternalServerError)
        };

        return result.ExecuteAsync(context);
    }
}
