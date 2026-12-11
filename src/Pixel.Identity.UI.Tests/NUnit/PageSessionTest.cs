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
        await InjectOidcSessionStorageAsync(Context).ConfigureAwait(false);
        // Lower the default action timeout (Playwright default is 30 s) so stuck tests fail faster,
        // while giving initial Blazor WASM navigations enough headroom under parallel execution
        Context.SetDefaultTimeout(5_000);
        Context.SetDefaultNavigationTimeout(15_000);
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
        // Start every fixture already signed in with animations disabled
        return new BrowserNewContextOptions
        {
            StorageState = SignedInStorageStateJson,
            ReducedMotion = ReducedMotion.Reduce
        };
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
