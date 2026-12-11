using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;

namespace Pixel.Identity.UI.Tests.PageModels.Applications;

internal class ApplicationPage
{
    protected readonly IPage Page;

    /// <summary>
    /// constructor
    /// </summary>
    /// <param name="page"></param>
    public ApplicationPage(IPage page)
    {
        Page = page;
    }

    public ILocator ClientIdInput => Page.Locator("input#txtClientId");

    public ILocator DisplayNameInput => Page.Locator("input#txtDisplayName");

    /// <summary>
    /// Set client id
    /// </summary>
    /// <param name="clientId"></param>
    /// <returns></returns>
    public async Task SetClientId(string clientId)
    {
        await Page.Locator("input#txtClientId").FillAsync(clientId);
    }

    /// <summary>
    /// Set display name
    /// </summary>
    /// <param name="displayName"></param>
    /// <returns></returns>
    public async Task SetDisplayName(string displayName)
    {
        await Page.Locator("input#txtDisplayName").FillAsync(displayName);
    }

    /// <summary>
    /// Set client secret
    /// </summary>
    /// <param name="clientSecret"></param>
    /// <returns></returns>
    public async Task SetClientSecret(string clientSecret)
    {
        await Page.Locator("input#txtClientSecret").FillAsync(clientSecret);
    }

    /// <summary>
    /// Set json web key set for the client
    /// </summary>
    /// <param name="jsonWebKeySet"></param>
    /// <returns></returns>
    public async Task SetJsonWebKey(string jsonWebKeySet)
    {
        await Page.Locator("textarea#txtJsonWebKeySet").FillAsync(jsonWebKeySet);
    }

    /// <summary>
    /// Set the application type for client
    /// </summary>
    /// <param name="applicationType"></param>
    /// <returns></returns>
    public async Task SetApplicationType(string applicationType)
    {
        await Page.Locator("input#cbApplicationType").ClickAsync();
        await SelectDropdownOptionAsync(applicationType);
    }

    /// <summary>
    /// Select client type in dropdown
    /// </summary>
    /// <returns></returns>
    public async Task SetClientType(string clientType)
    {
        await Page.Locator("input#cbClientType").ClickAsync();
        await SelectDropdownOptionAsync(clientType);
    }

    /// <summary>
    /// Select consent type in dropdown
    /// </summary>
    /// <returns></returns>
    public async Task SetConsentType(string consentType)
    {
        await Page.Locator("input#cbConsentType").ClickAsync();
        await SelectDropdownOptionAsync(consentType);
    }

    private async Task SelectDropdownOptionAsync(string optionText)
    {
        var options = Page.Locator("div.mud-popover-provider div.mud-list div.mud-list-item-text");
        await options.First.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 5000
        });
        var count = await options.CountAsync();
        for (var i = 0; i < count; i++)
        {
            var option = options.Nth(i);
            if ((await option.InnerTextAsync()).Trim().Equals(optionText))
            {
                await option.ClickAsync();
                return;
            }
        }
        Assert.Fail($"Dropdown option '{optionText}' was not found.");
    }

    /// <summary>
    /// set redirect uri 
    /// </summary>
    /// <param name="redirectUri"></param>
    /// <returns></returns>
    public async Task AddRedirectUri(IEnumerable<string> redirectUris)
    {
        foreach (var uri in redirectUris)
        {
            await Page.Locator("button#btnAddRedirectUri").ClickAsync();
            var dialog = Page.Locator("div[role='dialog']");
            await dialog.Locator("input#txtUri").FillAsync(uri);
            await dialog.Locator("button#btnAddUri").ClickAsync();
        }
    }  

    /// <summary>
    /// remove redirect uri 
    /// </summary>
    /// <param name="redirectUri"></param>
    /// <returns></returns>
    public async Task RemoveRedirectUri(IEnumerable<string> redirectUris)
    {
        var items = Page.Locator("div#redirectUriCollection div.mud-grid-item");
        await items.First.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 5000
        });
        foreach (var uri in redirectUris)
        {
            var removed = false;
            var count = await items.CountAsync();
            for (var i = 0; i < count; i++)
            {
                var item = items.Nth(i);
                var text = await item.InnerTextAsync();
                if (text.Trim().Equals(uri))
                {
                    await item.Locator("button").ClickAsync();
                    removed = true;
                    break;
                }
            }
            Assert.That(removed, Is.True, $"Redirect URI '{uri}' was not found.");
        }
    }

    /// <summary>
    /// set post logout redirect uri 
    /// </summary>
    /// <param name="postLogoutRedirectUri"></param>
    /// <returns></returns>
    public async Task AddPostLogoutRedirectUri(IEnumerable<string> postLogoutRedirectUris)
    {
        foreach (var uri in postLogoutRedirectUris)
        {
            await Page.Locator("button#btnAddPostLogoutRedirectUri").ClickAsync();
            var dialog = Page.Locator("div[role='dialog']");
            await dialog.Locator("input#txtUri").FillAsync(uri);
            await dialog.Locator("button#btnAddUri").ClickAsync();
        }
    }

    /// <summary>
    /// remove post logout redirect uri 
    /// </summary>
    /// <param name="redirectUri"></param>
    /// <returns></returns>
    public async Task RemovePostLogoutRedirectUri(IEnumerable<string> postLogoutRedirectUris)
    {
        var items = Page.Locator("div#postLogoutRedirectUriCollection div.mud-grid-item");
        await items.First.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 5000
        });
        foreach (var uri in postLogoutRedirectUris)
        {
            var removed = false;
            var count = await items.CountAsync();
            for (var i = 0; i < count; i++)
            {
                var item = items.Nth(i);
                var text = await item.InnerTextAsync();
                if (text.Trim().Equals(uri))
                {
                    await item.Locator("button").ClickAsync();
                    removed = true;
                    break;
                }
            }
            Assert.That(removed, Is.True, $"Post-logout redirect URI '{uri}' was not found.");
        }
    }

    /// <summary>
    /// Add specified scope to list of scope permissions
    /// </summary>
    /// <param name="scope"></param>
    /// <returns></returns>
    public async Task<bool> TryAddScope(string scope)
    {
        await Page.Locator("button#btnAddScope").ClickAsync();
        var dialog = Page.Locator("div[role='dialog']");
        await dialog.Locator("input.mud-select-input").FillAsync(scope);
        var matchingOption = Page.Locator("div.mud-popover-provider div.mud-list div.mud-list-item-text")
            .Filter(new LocatorFilterOptions
            {
                HasTextRegex = new Regex($"^\\s*{Regex.Escape(scope)}\\s*$")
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
        await dialog.Locator("button#btnAddScope").ClickAsync();
        return true;
    }

    /// <summary>
    /// Add specified permission
    /// </summary>
    /// <returns></returns>
    public async Task AddPermission(string permission)
    {
        var items = Page.Locator("#toggleItem");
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
            if (text.Trim().Equals(permission))
            {
                var toggleButton = item.Locator("button");
                var isPressed = await toggleButton.GetAttributeAsync("aria-pressed");
                Assert.That(
                    isPressed,
                    Is.EqualTo("true").Or.EqualTo("false"),
                    $"Permission '{permission}' had unexpected aria-pressed value '{isPressed}'.");
                if (isPressed == "false")
                {
                    await toggleButton.ClickAsync();
                }
                await Assertions.Expect(toggleButton).ToHaveAttributeAsync("aria-pressed", "true");
                return;
            }
        }
        Assert.Fail($"Permission '{permission}' was not found on the application form.");
    }

    /// <summary>
    /// Remove specified permission
    /// </summary>
    /// <returns></returns>
    public async Task RemovePermission(string permission)
    {
        var items = Page.Locator("#toggleItem");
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
            if (text.Trim().Equals(permission))
            {
                var toggleButton = item.Locator("button");
                var isPressed = await toggleButton.GetAttributeAsync("aria-pressed");
                Assert.That(
                    isPressed,
                    Is.EqualTo("true").Or.EqualTo("false"),
                    $"Permission '{permission}' had unexpected aria-pressed value '{isPressed}'.");
                if (isPressed == "true")
                {
                    await toggleButton.ClickAsync();
                }
                await Assertions.Expect(toggleButton).ToHaveAttributeAsync("aria-pressed", "false");
                return;
            }
        }
        Assert.Fail($"Permission '{permission}' was not found on the application form.");
    }

    /// <summary>
    /// set redirect uri 
    /// </summary>
    /// <param name="redirectUri"></param>
    /// <returns></returns>
    public async Task AddSetting(string key, string value)
    {
        await Page.Locator("button#btnAddSetting").ClickAsync();
        var dialog = Page.Locator("div[role='dialog']");
        await dialog.Locator("input#cbSetting").ClickAsync();
        var options = Page.Locator("div.mud-popover-provider div.mud-list div.mud-list-item-text");
        await options.First.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 5000
        });
        var selected = false;
        var count = await options.CountAsync();
        for (var i = 0; i < count; i++)
        {
            var option = options.Nth(i);
            if ((await option.InnerTextAsync()).Trim().Equals(key))
            {
                await option.ClickAsync();
                selected = true;
                break;
            }
        }
        Assert.That(selected, Is.True, $"Setting option '{key}' was not found.");
        var settingValueInput = dialog.Locator("input#txtSettingValue");
        await settingValueInput.FillAsync(value);
        await settingValueInput.PressAsync("Tab");
        await dialog.Locator("button#btnAddNewSetting").ClickAsync();
        await dialog.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Detached,
            Timeout = 5000
        });
    }

    /// <summary>
    /// remove redirect uri 
    /// </summary>
    /// <param name="redirectUri"></param>
    /// <returns></returns>
    public async Task RemoveSetting(string setting)
    {
        var items = Page.Locator("div#settingsPanel div.mud-grid-item");
        await items.First.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 5000
        });
        var removed = false;
        var count = await items.CountAsync();
        for (var i = 0; i < count; i++)
        {
            var item = items.Nth(i);
            var text = await item.InnerTextAsync();
            if (text.Trim().StartsWith(setting))
            {
                await item.Locator("button").ClickAsync();
                removed = true;
                break;
            }
        }
        Assert.That(removed, Is.True, $"Setting '{setting}' was not found.");
    }

    public async Task<List<string>> GetRedirectUrisAsync()
    {
        return await GetCollectionItemTextsAsync("div#redirectUriCollection");
    }

    public async Task<List<string>> GetPostLogoutRedirectUrisAsync()
    {
        return await GetCollectionItemTextsAsync("div#postLogoutRedirectUriCollection");
    }

    public async Task<List<string>> GetSettingsAsync()
    {
        return await GetCollectionItemTextsAsync("div#settingsPanel");
    }

    public async Task<bool> IsPermissionSelectedAsync(string permission)
    {
        var items = Page.Locator("#toggleItem");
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
            if (text.Trim().Equals(permission))
            {
                var isPressed = await item.Locator("button").GetAttributeAsync("aria-pressed");
                if (isPressed is "true" or "false")
                {
                    return isPressed == "true";
                }
                Assert.Fail($"Permission '{permission}' had unexpected aria-pressed value '{isPressed}'.");
            }
        }
        Assert.Fail($"Permission '{permission}' was not found on the application form.");
        return false;
    }

    private async Task<List<string>> GetCollectionItemTextsAsync(string containerSelector)
    {
        await Page.Locator(containerSelector).WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 5000
        });
        var items = Page.Locator($"{containerSelector} div.mud-grid-item");
        var count = await items.CountAsync();
        var results = new List<string>(count);
        for (var i = 0; i < count; i++)
        {
            results.Add((await items.Nth(i).InnerTextAsync()).Trim());
        }
        return results;
    }
}
