using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Playwright;
using Pixel.Identity.UI.Tests.Helpers;

namespace Pixel.Identity.UI.Tests.PageModels.Applications;

internal class AddApplicationPage : ApplicationPage
{
    /// <summary>
    /// constructor
    /// </summary>
    /// <param name="page"></param>
    public AddApplicationPage(IPage page) : base(page)
    {

    }

    /// <summary>
    /// Click on applications link to navigate to applications/list page if required
    /// and click the new application button on applications/list page
    /// </summary> 
    /// <returns></returns>
    public async Task GoToAsync()
    {
        if (!Page.Url.EndsWith("applications/list"))
        {
            await Page.RunAndWaitForRequestAsync(async () =>
            {
                await Page.ClickAsync("a[href='./applications/list']");
            }, request =>
            {
                return request.Url.EndsWith("api/applications") && request.Method == "GET";
            });
        }
        await Page.ClickAsync("#btnNew");
    }


    /// <summary>
    /// Select a preset in dropdown
    /// </summary>
    /// <returns></returns>
    public async Task ApplyPreset(string preset)
    {
        await Page.Locator("input#cbPresets+div.mud-select-input").ClickAsync();
        var count = await Page.Locator("div.mud-popover-provider div.mud-list div.mud-list-item-text").CountAsync();
        for (var i = 0; i < count; i++)
        {
            if ((await Page.Locator("div.mud-popover-provider div.mud-list div.mud-list-item-text").Nth(i).InnerTextAsync()).Equals(preset))
            {
                await Page.Locator("div.mud-popover-provider div.mud-list div.mud-list-item-text").Nth(i).ClickAsync();
                break;
            }
        }
    }

    /// <summary>
    /// Add a new application
    /// </summary>
    /// <param name="application"></param>
    /// <returns></returns>
    public async Task AddApplication(Application application)
    {
        await ApplyPreset(application.FromTemplate);
        await SetClientId(application.ClientId);
        await SetDisplayName(application.DisplayName);
        await SetApplicationType(application.ApplicationType);
        switch (application.FromTemplate)
        {
            case "Authorization Code Flow":
                await AddRedirectUri(application.RedirectUris);
                await AddPostLogoutRedirectUri(application.PostLogoutRedirectUris);
                break;
            case "Client Credentials Flow":
            case "Introspection":
                await SetClientSecret(application.ClientSecret);
                break;
            case "Device Authorization Flow":
                break;
            case "None":
                await SetConsentType(application.ConsentType);
                await SetClientType(application.ClientType);
                if (application.ClientType == "confidential")
                {
                    if (!string.IsNullOrEmpty(application.ClientSecret))
                    {
                        await SetClientSecret(application.ClientSecret);
                    }                
                    if(!string.IsNullOrEmpty(application.JsonWebKeySet))
                    {
                        await SetJsonWebKey(application.JsonWebKeySet);
                    }
                }
                foreach (var permission in application.Permissions)
                {
                    await AddPermission(permission);
                }
                if (application.RedirectUris.Any() && application.PostLogoutRedirectUris.Any())
                {
                    await AddRedirectUri(application.RedirectUris);
                    await AddPostLogoutRedirectUri(application.RedirectUris);
                }
                break;
        }
        if(application.Settings.Any())
        {
           foreach(var setting in application.Settings)
            {
                await AddSetting(setting.Key, setting.Value);
            }
        }
        await Submit(!string.IsNullOrEmpty(application.ClientSecret));

    }

    /// <summary>
    /// Click on Create Button and close success alert
    /// </summary>
    /// <param name="hasClientSecret"></param>
    /// <returns></returns>
    public async Task Submit(bool hasClientSecret)
    {
        await Page.Locator("button[type='submit']").ClickAsync();
        if (hasClientSecret)
        {
            await Page.Locator("div[role='dialog'] button").ClickAsync();
        }
        // The app navigates client-side (Blazor NavigateTo) after the 201, so Page.WaitForURLAsync
        // with a load state never completes. Assert the URL instead, as the fixtures do.
        await Assertions.Expect(Page).ToHaveURLAsync(new Regex(".*/applications/list"), new PageAssertionsToHaveURLOptions
        {
            Timeout = 15000
        });
        //wait for the snackbar to show up
        await Page.Locator("div.mud-snackbar").WaitForAsync(new LocatorWaitForOptions
        {
            Timeout = 5000
        });
        await Page.Locator("div.mud-snackbar.mud-alert-filled-success button").ClickAsync();
        await Page.WaitForSelectorAsync("div.mud-snackbar.mud-alert-filled-success", new PageWaitForSelectorOptions
        {
            State = WaitForSelectorState.Detached,
            Timeout = 5000
        });
    }
}

