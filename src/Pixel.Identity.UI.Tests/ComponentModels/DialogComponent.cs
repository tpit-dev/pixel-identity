using System.Threading.Tasks;
using Microsoft.Playwright;

namespace Pixel.Identity.UI.Tests.ComponentModels;

internal class DialogComponent
{
    protected readonly IPage Page;
    
    /// <summary>
    /// constructor
    /// </summary>
    /// <param name="page"></param>
    /// <param name="table"></param>
    public DialogComponent(IPage page)
    {
        Page = page;       
    }

    /// <summary>
    /// Return true if success dialog is found else false after closing the success or error dialog.
    /// </summary>
    /// <returns></returns>
    public async Task<bool> EnsureSuccessAsync()
    {
        await Page.Locator("div.mud-snackbar").WaitForAsync(new LocatorWaitForOptions
        {
            Timeout = 5000
        });

        if (await Page.Locator("div.mud-snackbar.mud-alert-filled-success button").IsVisibleAsync())
        {            
            await Page.Locator("div.mud-snackbar.mud-alert-filled-success button").ClickAsync();
            await Page.Locator("div.mud-snackbar.mud-alert-filled-success button").WaitForAsync(new LocatorWaitForOptions
            {
                Timeout = 5000,
                State = WaitForSelectorState.Detached
            });
            return true;
        }

        if (await Page.Locator("div.mud-snackbar.mud-alert-filled-error button").IsVisibleAsync())
        {
            await Page.Locator("div.mud-snackbar.mud-alert-filled-error button").ClickAsync();
            await Page.Locator("div.mud-snackbar.mud-alert-filled-error button").WaitForAsync(new LocatorWaitForOptions
            {
                Timeout = 5000,
                State = WaitForSelectorState.Detached
            });
            return false;
        }
        return false;
    }

    /// <summary>
    /// Return true if error dialog is found else false after closing the error or success dialog.
    /// </summary>
    /// <returns></returns>
    public async Task<bool> EnsureErrorAsync()
    {
        await Page.Locator("div.mud-snackbar").WaitForAsync(new LocatorWaitForOptions
        {
            Timeout = 5000
        });

        if (await Page.Locator("div.mud-snackbar.mud-alert-filled-error button").IsVisibleAsync())
        {
            await Page.Locator("div.mud-snackbar.mud-alert-filled-error button").ClickAsync();
            await Page.Locator("div.mud-snackbar.mud-alert-filled-error button").WaitForAsync(new LocatorWaitForOptions
            {
                Timeout = 5000,
                State = WaitForSelectorState.Detached
            });
            return true;
        }

        if (await Page.Locator("div.mud-snackbar.mud-alert-filled-success button").IsVisibleAsync())
        {
            await Page.Locator("div.mud-snackbar.mud-alert-filled-success button").ClickAsync();
            await Page.Locator("div.mud-snackbar.mud-alert-filled-success button").WaitForAsync(new LocatorWaitForOptions
            {
                Timeout = 5000,
                State = WaitForSelectorState.Detached
            });
            return false;
        }
        return false;
    }
}
