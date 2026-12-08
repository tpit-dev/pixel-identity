using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Pixel.Identity.Core.ViewModels;

namespace Pixel.Identity.Core.Controllers;

[ApiController]
[ApiExplorerSettings(IgnoreApi = true)]
public class ErrorController : Controller
{
    /// <summary>
    /// Error handler endpoint for dev environment which includes the stack trace
    /// </summary>
    /// <param name="webHostEnvironment"></param>
    /// <returns></returns>
    /// <exception cref="InvalidOperationException"></exception>
    [Route("/error-local-development")]
    public IActionResult ErrorLocalDevelopment([FromServices] IWebHostEnvironment webHostEnvironment)
    {
        if (webHostEnvironment.EnvironmentName != "Development")
        {
            throw new InvalidOperationException(
                "This shouldn't be invoked in non-development environments.");
        }       

        var context = HttpContext.Features.Get<IExceptionHandlerFeature>();

        //Api endpoints are prefixed with /api/end-point.
        //We want to return a json response in this case.
        if (context?.Path?.Contains("api", StringComparison.OrdinalIgnoreCase) == true)
        {
            return Problem(detail: context.Error?.StackTrace, title: context.Error?.Message);
        }

        //For razor pages or mvc pages, we want to return a view with error details
        return View("Error", new ErrorViewModel
        {
            RequestId = HttpContext.TraceIdentifier,
            Message = context?.Error?.Message,
            StackTrace = context?.Error?.StackTrace
        });
      
    }

    /// <summary>
    /// Error handler path for production environment which doesn't expose internal exception details
    /// </summary>
    /// <returns></returns>
        [Route("/error")]
        public IActionResult Error()
        {
            var response = HttpContext.GetOpenIddictServerResponse();
            if (response is not null)
            {
                return View("Error", new ErrorViewModel
                {
                    RequestId = HttpContext.TraceIdentifier,
                    Message = string.IsNullOrEmpty(response.ErrorDescription)
                        ? response.Error
                        : $"{response.Error}: {response.ErrorDescription}"
                });
            }

            var context = HttpContext.Features.Get<IExceptionHandlerFeature>();

        //Api endpoints are prefixed with /api/end-point.
        //We want to return a json response in this case.
        if (context?.Path?.Contains("api", StringComparison.OrdinalIgnoreCase) == true)
        {
            return Problem();
        }

        //For razor pages or mvc pages, return a generic error view without internal exception details
        return View("Error", new ErrorViewModel
        {
            RequestId = HttpContext.TraceIdentifier
        });
    }
}
