using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;
using Pixel.Identity.UI.Tests.ComponentModels;

namespace Pixel.Identity.UI.Tests.PageModels.Users;

internal class EditUserPage
{
    private readonly IPage _page;
    private readonly DialogComponent _dialogComponent;
    private readonly ClaimsManagerComponent _claimsManager;

    /// <summary>
    /// constructor
    /// </summary>
    /// <param name="page"></param>
    public EditUserPage(IPage page)
    {
        _page = page;
        _dialogComponent = new DialogComponent(_page);
        _claimsManager = new UserClaimsManagerComponent(_page, _dialogComponent);
    }

    /// <summary>
    /// Navigate to edit user page for a given userId
    /// </summary>
    /// <param name="baseUrl">Base URL of the identity application</param>
    /// <param name="userId">Id of the user to edit</param>
    /// <returns></returns>
    public async Task GoToAsync(string baseUrl, string userId)
    {
        await _page.GotoAsync($"{baseUrl.TrimEnd('/')}/users/edit/{Uri.EscapeDataString(userId)}");
    }


    /// <summary>
    /// Assign a new role to user
    /// </summary>
    /// <param name="roleToAdd"></param>
    /// <returns></returns>
    public async Task<bool> TryAddRole(string roleToAdd)
    {
        if (!await SelectAndSubmitRoleInDialogAsync(roleToAdd))
        {
            return false;
        }

        return await _dialogComponent.EnsureSuccessAsync();
    }

    /// <summary>
    /// Attempt to assign an already-assigned role and assert that the dialog displays the expected error
    /// </summary>
    public async Task AddDuplicateRoleAndExpectErrorAsync(string roleToAdd, string expectedError)
    {
        var submitted = await SelectAndSubmitRoleInDialogAsync(roleToAdd);
        Assert.That(submitted, Is.True, $"Role option '{roleToAdd}' was not found in the autocomplete list.");

        var dialog = _page.Locator("div[role='dialog']");
        await Assertions.Expect(dialog.Locator("div#errorMessage")).ToHaveTextAsync(expectedError);
        await dialog.Locator(".mud-dialog-title button").ClickAsync();
    }

    private async Task<bool> SelectAndSubmitRoleInDialogAsync(string roleToAdd)
    {
        await _page.Locator("button#btnAddRole").ClickAsync();
        var dialog = _page.Locator("div[role='dialog']");
        await dialog.Locator("input.mud-select-input").FillAsync(roleToAdd);
        var matchingOption = _page.Locator("div.mud-popover-provider div.mud-list div.mud-list-item-text")
            .Filter(new LocatorFilterOptions
            {
                HasTextRegex = new Regex($"^\\s*{Regex.Escape(roleToAdd)}\\s*$")
            })
            .First;

        try
        {
            await matchingOption.WaitForAsync(new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Visible,
                Timeout = 5000
            });
        }
        catch (TimeoutException)
        {
            await dialog.Locator(".mud-dialog-title button").ClickAsync();
            return false;
        }

        await matchingOption.ClickAsync();
        await dialog.Locator("button#btnAddRole").ClickAsync();
        return true;
    }

    /// Remove assigned role from user
    /// </summary>
    /// <param name="roleToRemove"></param>
    /// <returns></returns>
    public async Task<bool> TryRemoveRole(string roleToRemove)
    {
        var items = _page.Locator("div#rolesCollection div.mud-grid-item");
        await items.First.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 5000
        });
        var count = await items.CountAsync();
        for (var i = 0; i < count; i++)
        {
            var item = items.Nth(i);
            var text = await item.InnerTextAsync();
            if (text.Trim().Equals(roleToRemove))
            {
                await item.Locator("button").ClickAsync();
                return await _dialogComponent.EnsureSuccessAsync();
            }
        }
        return false;
    }

    /// <summary>
    /// Add a new claim to user
    /// </summary>
    /// <returns></returns>
    public async Task<bool> AddClaimAsync(string type, string value, bool includeInAccessToken, bool includeInIdentityToken)
    {
       return await _claimsManager.AddClaimAsync(type, value, includeInAccessToken, includeInIdentityToken);
    }

    /// <summary>
    /// Remove existing claims from user matching specified claimType and claimValue.
    /// </summary>
    /// <returns>Number of claims deleted</returns>
    public async Task<int> DeleteClaimsAsync(string claimType, string claimValue)
    {
        return await _claimsManager.DeleteClaimsAsync(claimType, claimValue);
    }
}
