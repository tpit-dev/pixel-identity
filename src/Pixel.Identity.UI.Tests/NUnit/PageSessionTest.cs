using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;

namespace Pixel.Identity.UI.Tests.NUnit;

/// <summary>
/// Inherit fixtures from PageSessionTest when you want all tests in fixture to execute in a single tab
/// e.g. login during setup and execute all test cases in same session in that fixture.
/// </summary>
internal class PageSessionTest : PlaywrightBrowserBase
{
    public IBrowserContext Context { get; private set; }

    public IPage Page { get; private set; }

    [OneTimeSetUp]
    public async Task PlaywrightSetup()
    {
        await EnsureSignedInStateAsync().ConfigureAwait(false);
        Context = await NewContext(ContextOptions()).ConfigureAwait(false);
        // Lower the default action timeout (Playwright default is 30 s) so stuck tests fail faster
        Context.SetDefaultTimeout(5_000);
        Page = await Context.NewPageAsync().ConfigureAwait(false);
    }

    [OneTimeTearDown]
    public async Task BrowserTearDown()
    {
        if (Context is not null)
        {
            await Context.CloseAsync().ConfigureAwait(false);
            Context = null;
            Page = null;
        }
    }

    public virtual BrowserNewContextOptions ContextOptions()
    {
        // Start every fixture already signed in
        return new BrowserNewContextOptions { StorageStatePath = SignedInStatePath };
    }

    public async Task<IBrowserContext> NewContext(BrowserNewContextOptions options)
    {
        return await Browser.NewContextAsync(options).ConfigureAwait(false);
    }

    public async Task<string> GetAccessTokenAsync()
    {
        return await GetAdminAccessTokenAsync(Page).ConfigureAwait(false);
    }
}
