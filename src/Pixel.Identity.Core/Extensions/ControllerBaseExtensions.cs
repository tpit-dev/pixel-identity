using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Pixel.Identity.Core
{
    /// <summary>
    /// Helpers producing RFC 7807 problem responses understood by the shared client parser.
    /// Model validation failures should use the built-in <c>ValidationProblem(ModelState)</c>.
    /// </summary>
    public static class ControllerBaseExtensions
    {
        extension(ControllerBase controller)
        {
            /// <summary>
            /// 400 for a request that is invalid for reasons other than model validation.
            /// </summary>
            public ObjectResult BadRequestProblem(string message)
                => controller.Problem(title: "Bad Request", detail: message, statusCode: StatusCodes.Status400BadRequest);

            /// <summary>
            /// 409 for a request that conflicts with current state (already exists, in use).
            /// </summary>
            public ObjectResult ConflictProblem(string message)
                => controller.Problem(title: "Conflict", detail: message, statusCode: StatusCodes.Status409Conflict);

            public ObjectResult NotFoundProblem(string message)
                => controller.Problem(detail: message, statusCode: StatusCodes.Status404NotFound);

            /// <summary>
            /// 400 validation problem keyed by <see cref="IdentityError.Code"/>.
            /// </summary>
            public ActionResult IdentityValidationProblem(IdentityResult result)
            {
                var modelState = new Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary();
                foreach (var error in result.Errors)
                {
                    modelState.AddModelError(error.Code, error.Description);
                }
                return controller.ValidationProblem(modelState);
            }
        }
    }
}
