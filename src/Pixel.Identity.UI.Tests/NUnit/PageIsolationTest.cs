using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;

namespace Pixel.Identity.UI.Tests.NUnit;

/// <summary>
/// Inherit fixtures from PageIsolationTest when each test requires a fresh, unauthenticated browser context
/// while still sharing the assembly-wide Playwright and browser instance.
/// </summary>
internal abstract class PageIsolationTest : PlaywrightBrowserBase
{
    public IBrowserContext Context { get; private set; }

    public IPage Page { get; private set; }

    [SetUp]
    public async Task PageSetup()
    {
        Context = await Browser.NewContextAsync(ContextOptions()).ConfigureAwait(false);
        Context.SetDefaultTimeout(15_000);
        Page = await Context.NewPageAsync().ConfigureAwait(false);
    }

    [TearDown]
    public async Task PageTearDown()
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
        return new BrowserNewContextOptions
        {
            ReducedMotion = ReducedMotion.Reduce
        };
    }
}
