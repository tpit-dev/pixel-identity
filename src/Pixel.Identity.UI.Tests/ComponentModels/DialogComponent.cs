using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;

namespace Pixel.Identity.UI.Tests.ComponentModels;

internal class DialogComponent
{
    protected readonly IPage Page;

    /// <summary>
    /// constructor
    /// </summary>
    /// <param name="page"></param>
    public DialogComponent(IPage page)
    {
        Page = page;
    }

    /// <summary>
    /// Return true if success snackbar is found else false after closing the success or error snackbar.
    /// </summary>
    /// <returns></returns>
    public async Task<bool> EnsureSuccessAsync()
    {
        return await WaitForAndDismissSnackbarAsync(expectSuccess: true);
    }

    /// <summary>
    /// Return true if error snackbar is found else false after closing the error or success snackbar.
    /// </summary>
    /// <returns></returns>
    public async Task<bool> EnsureErrorAsync()
    {
        return await WaitForAndDismissSnackbarAsync(expectSuccess: false);
    }

    /// <summary>
    /// Assert that a success snackbar is displayed and dismiss it.
    /// </summary>
    public async Task ExpectSuccessAsync()
    {
        Assert.That(await EnsureSuccessAsync(), Is.True, "Expected a success notification snackbar.");
    }

    /// <summary>
    /// Assert that an error snackbar containing the expected message is displayed and dismiss it.
    /// </summary>
    public async Task ExpectErrorContainingAsync(string expectedMessage)
    {
        var (isError, text) = await WaitForAndDismissSnackbarWithTextAsync(expectSuccess: false);
        Assert.That(isError, Is.True, $"Expected an error notification snackbar, but got: '{text}'.");
        Assert.That(text, Does.Contain(expectedMessage));
    }

    private async Task<bool> WaitForAndDismissSnackbarAsync(bool expectSuccess)
    {
        var (matched, _) = await WaitForAndDismissSnackbarWithTextAsync(expectSuccess);
        return matched;
    }

    private async Task<(bool Matched, string Text)> WaitForAndDismissSnackbarWithTextAsync(bool expectSuccess)
    {
        var snackbar = Page.Locator("div.mud-snackbar.mud-alert-filled-success, div.mud-snackbar.mud-alert-filled-error").First;
        await snackbar.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 5000
        });

        var classes = string.Empty;
        var text = string.Empty;
        try
        {
            classes = await snackbar.GetAttributeAsync("class") ?? string.Empty;
            text = (await snackbar.InnerTextAsync()).Trim();
        }
        catch (PlaywrightException)
        {
            // Snackbar detached right after becoming visible
        }

        var isSuccess = classes.Contains("mud-alert-filled-success");
        var isError = classes.Contains("mud-alert-filled-error");

        try
        {
            var closeButton = snackbar.Locator("button");
            if (await closeButton.IsVisibleAsync())
            {
                await closeButton.ClickAsync(new LocatorClickOptions { Timeout = 1000 });
            }
        }
        catch (PlaywrightException)
        {
            // Snackbar already auto-dismissed while attempting to click close
        }

        await snackbar.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Detached,
            Timeout = 5000
        });

        return (expectSuccess ? isSuccess : isError, text);
    }
}
