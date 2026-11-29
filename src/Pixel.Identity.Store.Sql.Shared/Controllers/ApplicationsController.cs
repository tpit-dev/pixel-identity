using MapsterMapper;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Abstractions;
using OpenIddict.EntityFrameworkCore.Models;
using Pixel.Identity.Shared.Request;
using Pixel.Identity.Shared.Responses;
using Pixel.Identity.Shared.ViewModels;

namespace Pixel.Identity.Store.Sql.Shared.Controllers;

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
        var filter = request.ApplicationFilter?.Trim();
        var hasFilter = !string.IsNullOrEmpty(filter);

        IQueryable<OpenIddictEntityFrameworkCoreApplication> ApplyFilter(IQueryable<object> apps)
        {
            var query = apps.OfType<OpenIddictEntityFrameworkCoreApplication>();
            return hasFilter
                ? query.Where(a => (a.DisplayName != null && a.DisplayName.Contains(filter)) ||
                                   (a.ClientId != null && a.ClientId.Contains(filter)))
                : query;
        }

        var count = hasFilter
            ? await ApplicationManager.CountAsync(ApplyFilter, cancellationToken)
            : await ApplicationManager.CountAsync(cancellationToken);

        var applicationDescriptors = new List<ApplicationViewModel>(Math.Max(0, request.Take));
        var pagedApps = ApplicationManager.ListAsync(
            apps => ApplyFilter(apps)
                .OrderBy(s => s.ClientId)
                .Skip(request.Skip)
                .Take(request.Take),
            cancellationToken);

        await foreach (var app in pagedApps)
        {
            var applicationDescriptor = Mapper.Map<ApplicationViewModel>(app);
            applicationDescriptor.ClientSecret = string.Empty;
            applicationDescriptors.Add(applicationDescriptor);
        }

        return new PagedList<ApplicationViewModel>(
            applicationDescriptors,
            (int) count,
            request.CurrentPage,
            request.PageSize);
    }
}
