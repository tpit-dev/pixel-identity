using MapsterMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Abstractions;
using OpenIddict.Validation.AspNetCore;
using Pixel.Identity.Shared;
using Pixel.Identity.Shared.Request;
using Pixel.Identity.Shared.Responses;
using Pixel.Identity.Shared.ViewModels;

namespace Pixel.Identity.Core.Controllers
{
    /// <summary>
    /// Api endpoint for managing application configurations in OpenIddict
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.CanManageApplications)]
    public abstract class ApplicationsController : ControllerBase
    {
        protected readonly IMapper Mapper;
        protected readonly IOpenIddictApplicationManager ApplicationManager;
        protected readonly ICorsPolicyProvider CorsPolicyProvider;

        /// <summary>
        /// constructor
        /// </summary>
        /// <param name="mapper"></param>
        /// <param name="applicationManager"></param>
        public ApplicationsController(IMapper mapper, IOpenIddictApplicationManager applicationManager, ICorsPolicyProvider corsPolicyProvider)
        {
            Mapper = mapper;
            ApplicationManager = applicationManager;
            CorsPolicyProvider = corsPolicyProvider;
        }
     
        /// <summary>
        /// Get all the available <see cref="OpenIddictApplicationDescriptor"/> that match request filter criteria
        /// </summary>
        /// <param name="request"><see cref="GetApplicationsRequest"/></param>
        /// <returns>Collection of <see cref="ApplicationViewModel"/></returns>
        [HttpGet]
        public abstract Task<PagedList<ApplicationViewModel>> GetAll([FromQuery] GetApplicationsRequest request, CancellationToken cancellationToken);

        /// <summary>
        /// Get <see cref="ApplicationViewModel"/> matching clientId
        /// </summary>
        /// <param name="clientId"></param>
        /// <returns></returns>
        [HttpGet("{clientId}")]
        public async Task<IActionResult> Get(string clientId, CancellationToken cancellationToken)
        {
            var app = await ApplicationManager.FindByClientIdAsync(clientId, cancellationToken);
            if (app is null)
            {
                return this.NotFoundProblem($"Failed to find application with clientId : {clientId}");
            }

            return Ok(Mapper.Map<ApplicationViewModel>(app));
        }

        /// <summary>
        /// Map the view model to an OpenIddict descriptor. Permissions, requirements, URIs and settings are copied by hand because
        /// the descriptor only exposes them as read-only collections, so mapping alone drops them.
        /// </summary>
        /// <param name="application"></param>
        /// <returns></returns>
        private OpenIddictApplicationDescriptor ToApplicationDescriptor(ApplicationViewModel application)
        {
            var descriptor = Mapper.Map<OpenIddictApplicationDescriptor>(application);
            foreach (var permission in application.Permissions)
                descriptor.Permissions.Add(permission);
            foreach (var requirement in application.Requirements)
                descriptor.Requirements.Add(requirement);
            foreach (var redirectUri in application.RedirectUris)
                descriptor.RedirectUris.Add(redirectUri);
            foreach (var postLogoutRedirectUri in application.PostLogoutRedirectUris)
                descriptor.PostLogoutRedirectUris.Add(postLogoutRedirectUri);
            foreach (var (key, value) in application.Settings)
                descriptor.Settings[key] = value;
            return descriptor;
        }

        /// <summary>
        /// Create a new <see cref="OpenIddictApplicationDescriptor"/>
        /// </summary>
        /// <param name="applicationDescriptor"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ApplicationViewModel applicationDescriptor, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);
            
            // Check the client ID first; OpenIddict throws an internal error on duplicate client IDs
            var exists = await ApplicationManager.FindByClientIdAsync(applicationDescriptor.ClientId, cancellationToken);
            if (exists != null)
                return this.ConflictProblem($"An application already exists with client ID {applicationDescriptor.ClientId}");

            var openIdApplicationDescriptor = ToApplicationDescriptor(applicationDescriptor);
            var result = await ApplicationManager.CreateAsync(openIdApplicationDescriptor, cancellationToken);
            if(applicationDescriptor.RedirectUris.Count > 0)
            {
                await AllowOriginsAsync(applicationDescriptor.RedirectUris, cancellationToken);
            }
            
            return CreatedAtAction(
                nameof(Get),
                new { clientId = applicationDescriptor.ClientId },
                Mapper.Map<ApplicationViewModel>(result));
        }

        /// <summary>
        /// Update details of <see cref="OpenIddictApplicationDescriptor"/>
        /// </summary>
        /// <param name="applicationDescriptor">Model carrying the changes </param>
        /// <returns></returns>
        [HttpPut]
        public async Task<IActionResult> Update([FromBody] ApplicationViewModel applicationDescriptor, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);
            
            if (string.IsNullOrEmpty(applicationDescriptor.Id))
            {
                return this.BadRequestProblem("Missing Id on model.");
            }
            
            var existing = await ApplicationManager.FindByIdAsync(applicationDescriptor.Id, cancellationToken);
            if (existing == null)
                return this.NotFoundProblem($"Failed to find application with Id : {applicationDescriptor.Id}");
                
            var openIdApplicationDescriptor = ToApplicationDescriptor(applicationDescriptor);
            var descriptorFromExisting = new OpenIddictApplicationDescriptor();
            await ApplicationManager.PopulateAsync(descriptorFromExisting, existing, cancellationToken);
            
            //No new secret to update. Populate existing on descriptor before updating
            if (applicationDescriptor.IsConfidentialClient)
            {                     
                if(string.IsNullOrEmpty(applicationDescriptor.ClientSecret))
                {
                    openIdApplicationDescriptor.ClientSecret = descriptorFromExisting.ClientSecret;
                }
                if(string.IsNullOrEmpty(applicationDescriptor.JsonWebKeySet))
                {
                    openIdApplicationDescriptor.JsonWebKeySet = descriptorFromExisting.JsonWebKeySet;
                }
            }

            if(!openIdApplicationDescriptor.RedirectUris.ToHashSet().SetEquals(descriptorFromExisting.RedirectUris))
            {
                await RemoveOriginsAsync(descriptorFromExisting.RedirectUris, applicationDescriptor.Id, cancellationToken);
                await AllowOriginsAsync(applicationDescriptor.RedirectUris, cancellationToken);
            }
                    
            await ApplicationManager.UpdateAsync(existing, openIdApplicationDescriptor, cancellationToken);
            
            return Ok();
        }

        /// <summary>
        /// Delete an application given it's clientId
        /// </summary>
        /// <param name="clientId"></param>
        /// <returns></returns>
        [HttpDelete("{clientId}")]
        public async Task<IActionResult> Delete(string clientId, CancellationToken cancellationToken)
        {
            var existing = await ApplicationManager.FindByClientIdAsync(clientId, cancellationToken);
            if (existing == null)
                return this.NotFoundProblem($"Failed to find application with Id : {clientId}");
            
            await ApplicationManager.DeleteAsync(existing, cancellationToken);
            var descriptor = Mapper.Map<ApplicationViewModel>(existing);
            if (descriptor.RedirectUris.Any())
            {
                await RemoveOriginsAsync(descriptor.RedirectUris, cancellationToken: cancellationToken);
            }

            return NoContent();
        }

        /// <summary>
        /// Add a uri to list of allowed origins on default cors policy
        /// </summary>
        /// <param name="origins"></param>
        /// <returns></returns>
        protected virtual async Task AllowOriginsAsync(IEnumerable<Uri> origins, CancellationToken cancellationToken)
        {
            var defaultCorsPolicy = await CorsPolicyProvider.GetPolicyAsync(HttpContext, null);         
            foreach (var uri in origins)
            {
                var origin = $"{uri.Scheme}://{uri.Authority}";
                if (!defaultCorsPolicy.Origins.Contains(origin))
                {
                    defaultCorsPolicy.Origins.Add(origin);
                }
            }
        }

        /// <summary>
        /// Remmove a uri from list of allowed origins on default cors policy
        /// </summary>
        /// <param name="origins"></param>
        /// <returns></returns>
        protected virtual async Task RemoveOriginsAsync(IEnumerable<Uri> origins, string excludingApplicationId = null, CancellationToken cancellationToken = default)
        {
            var defaultCorsPolicy = await CorsPolicyProvider.GetPolicyAsync(HttpContext, null);
            foreach (var uri in origins)
            {
                var origin = $"{uri.Scheme}://{uri.Authority}";
                if (defaultCorsPolicy.Origins.Contains(origin) &&
                    !await IsOriginUsedByAnotherApplicationAsync(uri, excludingApplicationId, cancellationToken))
                {
                    defaultCorsPolicy.Origins.Remove(origin);
                }
            }
        }

        private async Task<bool> IsOriginUsedByAnotherApplicationAsync(Uri origin, string excludingApplicationId, CancellationToken cancellationToken)
        {
            await foreach (var application in ApplicationManager.ListAsync(apps => apps, cancellationToken))
            {
                var descriptor = Mapper.Map<ApplicationViewModel>(application);
                if (string.Equals(descriptor.Id, excludingApplicationId, StringComparison.Ordinal))
                {
                    continue;
                }

                if (descriptor.RedirectUris.Any(uri =>
                    string.Equals(uri.Scheme, origin.Scheme, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(uri.Authority, origin.Authority, StringComparison.OrdinalIgnoreCase)))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
