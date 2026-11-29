using MapsterMapper;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Abstractions;
using OpenIddict.MongoDb.Models;
using Pixel.Identity.Shared.Request;
using Pixel.Identity.Shared.Responses;
using Pixel.Identity.Shared.ViewModels;

namespace Pixel.Identity.Store.Mongo.Controllers;

/// <inheritdoc/>
public class ApplicationsController : Core.Controllers.ApplicationsController
{
    /// <summary>
    /// constructor
    /// </summary>
    /// <param name="mapper"></param>
    /// <param name="applicationManager"></param>
    public ApplicationsController(IMapper mapper, IOpenIddictApplicationManager applicationManager, ICorsPolicyProvider corsPolicyProvider)
        : base(mapper, applicationManager, corsPolicyProvider)
    {
    }

    /// <inheritdoc/>
    [HttpGet]
    public override async Task<PagedList<ApplicationViewModel>> GetAll([FromQuery] GetApplicationsRequest request, CancellationToken cancellationToken)
    {
        var applicationDescriptors = new List<ApplicationViewModel>();

        Func<IQueryable<object>, IQueryable<OpenIddictMongoDbApplication>> query;
        long count = 0;
        if (string.IsNullOrEmpty(request.ApplicationFilter))
        {
            query = apps => apps.Where(app => app is OpenIddictMongoDbApplication)
                .Select(s => s as OpenIddictMongoDbApplication).OrderBy(s => s.ClientId)
                .Skip(request.Skip).Take(request.Take);
            count = await ApplicationManager.CountAsync();
        }
        else
        {
            query = apps => apps.Where(app => app is OpenIddictMongoDbApplication &&
                ((app as OpenIddictMongoDbApplication).DisplayName.Contains(request.ApplicationFilter)
                || (app as OpenIddictMongoDbApplication).ClientId.Contains(request.ApplicationFilter)))
               .Select(s => s as OpenIddictMongoDbApplication).OrderBy(s => s.ClientId)
               .Skip(request.Skip).Take(request.Take);
            count = await ApplicationManager.CountAsync(query, cancellationToken);
        }

        await foreach (var app in ApplicationManager.ListAsync(query, cancellationToken))
        {
            var applicationDescriptor = Mapper.Map<ApplicationViewModel>(app);            
            applicationDescriptors.Add(applicationDescriptor);
        }

        return new PagedList<ApplicationViewModel>
        {
            Items = applicationDescriptors,
            ItemsCount = (int)count,
            CurrentPage = request.CurrentPage,            
            PageCount = (int)Math.Ceiling(count / (double)request.PageSize),
            PageSize = request.PageSize
        };
    }
}
