using MapsterMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Abstractions;
using OpenIddict.MongoDb.Models;
using Pixel.Identity.Core;
using Pixel.Identity.Shared;
using Pixel.Identity.Shared.Request;
using Pixel.Identity.Shared.Responses;
using Pixel.Identity.Shared.ViewModels;

namespace Pixel.Identity.Store.Mongo.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Policy = Policies.CanManageScopes)]
    public class ScopesController : Core.Controllers.ScopesController
    {
        private readonly IOpenIddictApplicationManager _applicationManager;

        public ScopesController(IMapper mapper, IOpenIddictScopeManager scopeManager ,
            IOpenIddictApplicationManager applicationManager) : base(mapper, scopeManager)
        {
            _applicationManager = applicationManager;
        }

        ///<inheritdoc/>
        [HttpGet]
        public override async Task<PagedList<ScopeViewModel>> GetAll([FromQuery] GetScopesRequest request, CancellationToken cancellationToken)
        {           
            var scopeDescriptors = new List<ScopeViewModel>();
            long count = 0;
            Func<IQueryable<object>, IQueryable<OpenIddictMongoDbScope>> query;
            if (string.IsNullOrEmpty(request.ScopesFilter))
            {
                query = scopes => scopes.Skip(request.Skip).Take(request.Take).Select(s => s as OpenIddictMongoDbScope);
                count = await ScopeManager.CountAsync();
            }
            else
            {
                query = scopes => scopes.Where(s => (s as OpenIddictMongoDbScope).DisplayName.StartsWith(request.ScopesFilter)
                || (s as OpenIddictMongoDbScope).Name.Contains(request.ScopesFilter))
               .Take(request.Take).Skip(request.Skip).Select(s => s as OpenIddictMongoDbScope);
                count = await ScopeManager.CountAsync(query, cancellationToken);
            }
                       
            await foreach (var scope in ScopeManager.ListAsync(query, cancellationToken))
            {
                var scopeDescriptor = Mapper.Map<ScopeViewModel>(scope);
                scopeDescriptors.Add(scopeDescriptor);
            }

            return new PagedList<ScopeViewModel>
            {
                Items = scopeDescriptors,
                ItemsCount = (int)count,
                CurrentPage = request.CurrentPage,
                PageCount = request.PageSize
            };
        }

        ///<inheritdoc/>
        [HttpDelete("{scopeId}")]
        public override async Task<IActionResult> Delete(string scopeId, CancellationToken cancellationToken)
        {
            var result = await ScopeManager.FindByIdAsync(scopeId, cancellationToken);
            var scope = Mapper.Map<ScopeViewModel>(result);
            if (scope != null)
            {
                Func<IQueryable<object>, IQueryable<OpenIddictMongoDbApplication>> query
                   = apps => apps.Where(app => (app as OpenIddictMongoDbApplication)
                     .Permissions.Any(p => p.Contains(scope.Name)))
                     .Select(s => s as OpenIddictMongoDbApplication);
                var count = await _applicationManager.CountAsync(query, cancellationToken);
                if (count > 0)
                {
                    return this.ConflictProblem($"Scope is in use by {count} applications.");
                }
                await ScopeManager.DeleteAsync(result, cancellationToken);
                return Ok();
            }
            return this.NotFoundProblem($"Scope with id : {scopeId}  doesn't exist");
        }
    }
}
