using MapsterMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Abstractions;
using OpenIddict.EntityFrameworkCore.Models;
using Pixel.Identity.Core;
using Pixel.Identity.Shared;
using Pixel.Identity.Shared.Request;
using Pixel.Identity.Shared.Responses;
using Pixel.Identity.Shared.ViewModels;

namespace Pixel.Identity.Store.Sql.Shared.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Policy = Policies.CanManageScopes)]
    public class ScopesController : Core.Controllers.ScopesController
    {
        private readonly IOpenIddictApplicationManager _applicationManager;

        public ScopesController(IMapper mapper, IOpenIddictScopeManager scopeManager,
            IOpenIddictApplicationManager applicationManager) : base(mapper, scopeManager)
        {
            _applicationManager = applicationManager;
        }

        ///<inheritdoc/>
        [HttpGet]
        public override async Task<PagedList<ScopeViewModel>> GetAll([FromQuery] GetScopesRequest request, CancellationToken cancellationToken)
        {
            var filter = request.ScopesFilter?.Trim();
            var hasFilter = !string.IsNullOrEmpty(filter);

            IQueryable<OpenIddictEntityFrameworkCoreScope> ApplyFilter(IQueryable<object> scopes)
            {
                var query = scopes.OfType<OpenIddictEntityFrameworkCoreScope>();
                return hasFilter
                    ? query.Where(s => s.DisplayName.Contains(filter) || s.Name.Contains(filter))
                    : query;
            }

            var count = hasFilter
                ? await ScopeManager.CountAsync(ApplyFilter, cancellationToken)
                : await ScopeManager.CountAsync(cancellationToken);

            var scopeDescriptors = new List<ScopeViewModel>(Math.Max(0, request.Take));
            var pagedScopes = ScopeManager.ListAsync(
                scopes => ApplyFilter(scopes).OrderBy(s => s.Name).Skip(request.Skip).Take(request.Take),
                cancellationToken);

            await foreach (var scope in pagedScopes)
            {
                scopeDescriptors.Add(Mapper.Map<ScopeViewModel>(scope));
            }

            return new PagedList<ScopeViewModel>(scopeDescriptors, (int)count, request.CurrentPage, request.PageSize);
        }

        ///<inheritdoc/>
        [HttpDelete("{scopeId}")]
        public override async Task<IActionResult> Delete(string scopeId, CancellationToken cancellationToken)
        {
            var scope = await ScopeManager.FindByIdAsync(scopeId, cancellationToken);
            if (scope == null)
            {
                return this.NotFoundProblem($"Scope with id '{scopeId}' doesn't exist");
            }

            var scopeName = await ScopeManager.GetNameAsync(scope, cancellationToken);
            if (!string.IsNullOrEmpty(scopeName))
            {
                var scopePermission = $"{OpenIddictConstants.Permissions.Prefixes.Scope}{scopeName}";

                var count = await _applicationManager.CountAsync(
                    apps => apps.OfType<OpenIddictEntityFrameworkCoreApplication>()
                        .Where(app => app.Permissions.Contains(scopePermission)),
                    cancellationToken);

                if (count > 0)
                {
                    return this.ConflictProblem($"Scope is in use by {count} applications.");
                }
            }

            await ScopeManager.DeleteAsync(scope, cancellationToken);
            return NoContent();
        }
    }
}
