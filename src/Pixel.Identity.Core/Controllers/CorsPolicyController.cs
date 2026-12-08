using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Abstractions;
using OpenIddict.Validation.AspNetCore;
using Pixel.Identity.Shared;

namespace Pixel.Identity.Core.Controllers
{
    /// <summary>
    /// Manage allowed origins for default cors policy
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.CanManageApplications)]
    public abstract class CorsPolicyController : ControllerBase
    {
        protected readonly IConfiguration Configuration;
        protected readonly ICorsPolicyProvider CorsPolicyProvider;
        protected readonly IOpenIddictApplicationManager ApplicationManager;

        /// <summary>
        /// constructor
        /// </summary>
        /// <param name="configuration"></param>
        /// <param name="corsPolicyProvider"></param>
        /// <param name="applicationManager"></param>
        public CorsPolicyController(IConfiguration configuration, ICorsPolicyProvider corsPolicyProvider, IOpenIddictApplicationManager applicationManager)
        {
            Configuration = configuration; 
            CorsPolicyProvider = corsPolicyProvider;
            ApplicationManager = applicationManager;
        }

        /// <summary>
        /// Get allowed origins list on default cors policy
        /// </summary>
        /// <returns></returns>
        [HttpGet("list/origins")]
        public async Task<IActionResult> GetAllowedOrigins()
        {
           var defaultCorsPolicy = await CorsPolicyProvider.GetPolicyAsync(HttpContext, null);
           return Ok(defaultCorsPolicy.Origins);
        }

        /// <summary>
        /// Add specified origins to the list of allowed origins on default cors policy.
        /// </summary>
        /// <param name="origins"></param>
        /// <returns></returns>
        //[HttpPost("allow/origins")]
        //public async Task<IActionResult> AddOrigins(IEnumerable<string> origins)
        //{
        //    var defaultCorsPolicy = await corsPolicyProvider.GetPolicyAsync(this.HttpContext, null);
        //    foreach (var uri in origins.Select(s => new Uri(s)))
        //    {
        //        string origin = $"{uri.Scheme}://{uri.Authority}";
        //        if (!defaultCorsPolicy.Origins.Contains(origin))
        //        {
        //            defaultCorsPolicy.Origins.Add(origin);
        //        }
        //    }
        //    return Ok();
        //}

        /// <summary>
        /// Remove specified origins from the list of allowed origins on default cors policy
        /// </summary>
        /// <param name="origins"></param>
        /// <returns></returns>
        //[HttpPost("remove/origins")]
        //public async Task<IActionResult> RemoveOrigins(IEnumerable<string> origins)
        //{
        //    var defaultCorsPolicy = await corsPolicyProvider.GetPolicyAsync(this.HttpContext, null);
        //    foreach (var uri in origins.Select(s => new Uri(s)))
        //    {
        //        string origin = $"{uri.Scheme}://{uri.Authority}";
        //        if (defaultCorsPolicy.Origins.Contains(origin))
        //        {
        //            defaultCorsPolicy.Origins.Remove(origin);
        //        }
        //    }
        //    return Ok();
        //}

        /// <summary>
        /// Refresh allowed origins from AllowedOrigins configuration and redirect uri's of configured applications
        /// </summary>
        /// <returns></returns>
        [HttpPost("/refresh/origins")]
        public async Task<IActionResult> RefreshOrigins(CancellationToken cancellationToken)
        {
            var defaultCorsPolicy = await CorsPolicyProvider.GetPolicyAsync(HttpContext, null);
           
            defaultCorsPolicy.Origins.Clear();
          
            var allowedOrigins = Configuration["AllowedOrigins"];
            foreach (var item in allowedOrigins?.Split(';') ?? Enumerable.Empty<string>())
            {
                defaultCorsPolicy.Origins.Add(item);
            }

            await foreach (var app in ListApplicationsAsync(cancellationToken))
            {
                var redirectUris = await ApplicationManager.GetRedirectUrisAsync(app, cancellationToken);
                foreach (var uri in redirectUris.Select(s => new Uri(s)))
                {
                    var origin = $"{uri.Scheme}://{uri.Authority}";
                    if (!defaultCorsPolicy.Origins.Contains(origin))
                    {
                        defaultCorsPolicy.Origins.Add(origin);
                    }
                }
            }
            return Ok();
        }

        /// <summary>
        /// Get all the available applications
        /// </summary>
        /// <returns></returns>
        protected abstract IAsyncEnumerable<object> ListApplicationsAsync(CancellationToken cancellationToken);
        
    }
}
