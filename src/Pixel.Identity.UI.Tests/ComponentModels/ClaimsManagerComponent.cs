using System;
using System.Threading.Tasks;
using Microsoft.Playwright;

namespace Pixel.Identity.UI.Tests.ComponentModels;

internal abstract class ClaimsManagerComponent
{
    private readonly IPage _page;
    private readonly TableComponent _claimsTable;
    private readonly DialogComponent _dialogComponent;

    /// <summary>
    /// constructor
    /// </summary>
    /// <param name="page"></param>
    public ClaimsManagerComponent(IPage page) : this(page, new DialogComponent(page))
    {
    }
      

    /// <summary>
    /// constructor
    /// </summary>
    /// <param name="page"></param>
    public ClaimsManagerComponent(IPage page, DialogComponent dialogComponent)
    {
        _page = page;
        _dialogComponent = dialogComponent;
        _claimsTable = new TableComponent(page, page.Locator("#tblClaims"));
    }

    protected abstract string GetApiBasePath();  

    /// <summary>
    /// Add a new claim to owner
    /// </summary>
    /// <param name="type">type of claim</param>
    /// <param name="value">value of claim</param>
    /// <param name="includeInAccessToken">Indicate if claim should be included in access token</param>
    /// <param name="includeInIdentityToken">Indicate if claim should be included in identity token</param>
    /// <returns></returns>
    public async Task<bool> AddClaimAsync(string type, string value, bool includeInAccessToken, bool includeInIdentityToken)
    {
        await _page.ClickAsync("#btnNewClaim");
        await _page.FillAsync("#txtClaimType", type);
        await _page.FillAsync("#txtClaimValue", value);
        await _page.SetCheckedAsync("#cbIncludeInAccessToken", includeInAccessToken);
        await _page.SetCheckedAsync("#cbIncludeInIdentityToken", includeInIdentityToken);
        await _page.RunAndWaitForResponseAsync(async () =>
        {
            await _page.Locator("#btnAddNewClaim").ClickAsync();
        }, response =>
        {
            return response.Url.EndsWith($"{GetApiBasePath()}/add/claim") && response.Request.Method == "POST";
        });

        var success = await _dialogComponent.EnsureSuccessAsync();

        if (!success)
        {
            //close the claim dialog and return false indicating failure
            await _page.Locator("div[role='dialog'] .mud-dialog-title button").ClickAsync();
        }
        return success;
    }

    /// <summary>
    /// Search for claim matching specified filter
    /// </summary>
    /// <param name="filter">filter to apply</param>
    /// <returns></returns>
    public async Task SearchForClaimAsync(string filter)
    {
        await _claimsTable.SearchAsync(filter);
    }

    /// <summary>
    /// Update all claims matching claimType and claimValue
    /// </summary>
    /// <param name="claimType">current type of claim</param>
    /// <param name="claimValue">current value of claim</param>
    /// <param name="newClaimType">new type of claim</param>
    /// <param name="newClaimValue">new value of claim</param>
    /// <param name="newIncludeInAccessToken">new value of whether to include claim in access token</param>
    /// <param name="newIncludeInIdentityToken">new value of whether to include claim in identity token</param>
    /// <returns></returns>
    public async Task<int> EditClaimsAsync(string claimType, string claimValue, string newClaimType, string newClaimValue,
        bool newIncludeInAccessToken, bool newIncludeInIdentityToken)
    {
        await _claimsTable.SearchAsync(claimType);
        var identityUnchanged = string.Equals(claimType, newClaimType, StringComparison.Ordinal)
                                && string.Equals(claimValue, newClaimValue, StringComparison.Ordinal);
        var startIndex = 0;
        var editedCount = 0;
        while (true)
        {
            var (row, matchedIndex) = await FindFirstMatchingRowAsync(claimType, claimValue, startIndex);
            if (row is null)
            {
                break;
            }

            await row.Locator("#btnEdit").ClickAsync();
            await row.Locator("#txtClaimType").FillAsync(newClaimType);
            await row.Locator("#txtClaimValue").FillAsync(newClaimValue);
            await row.Locator("#cbIncludeInAccessToken").SetCheckedAsync(newIncludeInAccessToken);
            await row.Locator("#cbIncludeInIdentityToken").SetCheckedAsync(newIncludeInIdentityToken);
            await _page.RunAndWaitForResponseAsync(async () =>
            {
                await row.Locator("button").Nth(0).ClickAsync();
            }, response =>
            {
                return response.Url.EndsWith($"{GetApiBasePath()}/update/claim") && response.Request.Method == "POST";
            });
            if (!await _dialogComponent.EnsureSuccessAsync())
            {
                break;
            }

            editedCount++;
            startIndex = identityUnchanged ? matchedIndex + 1 : 0;
        }
        return editedCount;
    }

    /// <summary>
    /// Delete all the claims matching claimType and claimValue
    /// </summary>
    /// <param name="claimType"></param>
    /// <param name="claimValue"></param>
    /// <returns>Number of deleted rows</returns>
    public async Task<int> DeleteClaimsAsync(string claimType, string claimValue)
    {
        await _claimsTable.SearchAsync(claimType);
        var deletedCount = 0;
        while (true)
        {
            var (row, _) = await FindFirstMatchingRowAsync(claimType, claimValue);
            if (row is null)
            {
                break;
            }

            await row.Locator("#btnDelete").ClickAsync();
            if (!await _dialogComponent.EnsureSuccessAsync())
            {
                break;
            }

            deletedCount++;
        }
        return deletedCount;
    }

    private async Task<(ILocator Row, int Index)> FindFirstMatchingRowAsync(string claimType, string claimValue, int startIndex = 0)
    {
        var rowCount = await _claimsTable.GetRowCountAsync();
        for (var i = startIndex; i < rowCount; i++)
        {
            var row = _claimsTable.Rows.Nth(i);
            var tdType = row.Locator("#tdType");
            if (await tdType.CountAsync() == 0)
            {
                continue;
            }
            var isClaimTypeMatch = (await tdType.TextContentAsync())?.Trim().Equals(claimType) ?? false;
            var isClaimValueMatch = (await row.Locator("#tdValue").TextContentAsync())?.Trim().Equals(claimValue) ?? false;
            if (isClaimTypeMatch && isClaimValueMatch)
            {
                return (row, i);
            }
        }
        return (null, -1);
    }
}

internal class UserClaimsManagerComponent : ClaimsManagerComponent
{
    public UserClaimsManagerComponent(IPage page) : base(page)
    {
    }
  
    public UserClaimsManagerComponent(IPage page, DialogComponent dialogComponent) : base(page, dialogComponent)
    {
       
    }

    protected override string GetApiBasePath()
    {
        return "/api/users";
    }
}

internal class RoleClaimsManagerComponent : ClaimsManagerComponent
{
    public RoleClaimsManagerComponent(IPage page) : base(page)
    {
    }

    public RoleClaimsManagerComponent(IPage page, DialogComponent dialogComponent) : base(page, dialogComponent)
    {

    }

    protected override string GetApiBasePath()
    {
        return "/api/roles";
    }
}
