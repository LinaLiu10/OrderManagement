using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using OrderManagement.Application;

namespace OrderManagement.Web.Controllers;

public class ProductNotFoundFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is ProductNotFoundException)
        {
            context.Result = new ViewResult
            {
                ViewName = "ProductNotFound",
                StatusCode = 404
            };
        }
    }
}
