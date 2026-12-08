using MapsterMapper;
using Microsoft.AspNetCore.Authorization;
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
    /// Api endpoint for managing scopes in OpenIddict
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.CanManageScopes)]
    public abstract class ScopesController : ControllerBase
    {
        protected readonly IMapper Mapper;
        protected readonly IOpenIddictScopeManager ScopeManager;

        public ScopesController(IMapper mapper, IOpenIddictScopeManager scopeManager)
        {
            Mapper = mapper;
            ScopeManager = scopeManager;
        }

        /// <summary>
        /// Map the view model to an OpenIddict descriptor. Resources are copied by hand because
        /// the descriptor only exposes them as a read-only collection, so mapping alone drops them.
        /// </summary>
        private OpenIddictScopeDescriptor ToScopeDescriptor(ScopeViewModel scope)
        {
            var descriptor = Mapper.Map<OpenIddictScopeDescriptor>(scope);
            foreach (var resource in scope.Resources ?? [])
            {
                descriptor.Resources.Add(resource);
            }
            return descriptor;
        }

        /// <summary>
        /// Get all the scpoes matching request criteria
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpGet]
        public abstract Task<PagedList<ScopeViewModel>> GetAll([FromQuery] GetScopesRequest request, CancellationToken cancellationToken);
      

        [HttpGet("id/{id}")]
        public async Task<ScopeViewModel> Get(string id, CancellationToken cancellationToken)
        {
            var result = await ScopeManager.FindByIdAsync(id, cancellationToken);
            var scope = Mapper.Map<ScopeViewModel>(result);               
            return scope;
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ScopeViewModel scope, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);
            
            // Check the name first; OpenIddict throws an internal error on duplicate names
            var exists = await ScopeManager.FindByNameAsync(scope.Name, cancellationToken);
            if (exists != null)
                return this.ConflictProblem($"A scope already exists with name {scope.Name}");

            var scopeDescriptor = ToScopeDescriptor(scope);
            await ScopeManager.CreateAsync(scopeDescriptor, cancellationToken);
            return Ok();
        }

        [HttpPut]
        public async Task<IActionResult> Update([FromBody] ScopeViewModel scope, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);
            
            if (string.IsNullOrEmpty(scope.Id))
            {
                return this.BadRequestProblem("Missing Id on scope.");
            }
            
            var existing = await ScopeManager.FindByIdAsync(scope.Id, cancellationToken);
            if (existing == null)
                return this.NotFoundProblem($"Failed to find scope with Id : {scope.Id}");
            
            var openIdScopeDescriptor = ToScopeDescriptor(scope);
            await ScopeManager.UpdateAsync(existing, openIdScopeDescriptor, cancellationToken);
            return Ok();
        }

        /// <summary>
        /// Delete a scope with given Id if it is not in active use by any application
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpDelete("{scopeId}")]
        public abstract Task<IActionResult> Delete(string scopeId, CancellationToken cancellationToken);
    }
}
