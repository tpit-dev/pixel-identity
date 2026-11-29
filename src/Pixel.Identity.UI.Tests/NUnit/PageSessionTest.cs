using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;
using Pixel.Identity.UI.Tests.Helpers;
using Pixel.Identity.UI.Tests.PageModels;

namespace Pixel.Identity.UI.Tests.NUnit;

/// <summary>
/// Inherit fixtures from PageSessionTest when you want all tests in fixture to execute in a single tab
/// e.g. login during setup and execute all test case in same session in that fixture.
/// </summary>
internal class PageSessionTest
{
    public static string BrowserName => (Environment.GetEnvironmentVariable("BROWSER") ?? Microsoft.Playwright.BrowserType.Chromium).ToLower();

    private static readonly Task<IPlaywright> PlaywrightTask = Microsoft.Playwright.Playwright.CreateAsync();

    // Signed-in session shared by all fixtures, so the login only runs once per test run
    private static readonly string SignedInStatePath = Path.Combine(AppContext.BaseDirectory, "signed-in-state.json");
    private static readonly SemaphoreSlim SignedInStateLock = new(1, 1);
    private static bool _signedInStateCreated;

    public IPlaywright Playwright { get; private set; }
    
    public IBrowserType BrowserType { get; private set; }
   
    public IBrowser Browser { get; internal set; } 
   
    public IBrowserContext Context { get; private set; }
   
    public IPage Page { get; private set; }

    [OneTimeSetUp]
    public async Task PlaywrightSetup()
    {       
        Playwright = await PlaywrightTask.ConfigureAwait(false);
        BrowserType = Playwright[BrowserName];    
        Assert.That(BrowserType, Is.Not.Null, $"The requested browser ({BrowserName}) could not be found - make sure your BROWSER env variable is set correctly.");
        Browser = await BrowserType.LaunchAsync(new()
        {
            Headless = Environment.GetEnvironmentVariable("HEADED") != "1"
        });
        await EnsureSignedInStateAsync().ConfigureAwait(false);
        Context = await NewContext(ContextOptions()).ConfigureAwait(false);
        // Lower the default action timeout (Playwright default is 30 s) so stuck tests fail faster
        Context.SetDefaultTimeout(5_000);
        Page = await Context.NewPageAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Log in once for the whole test run and save the session to a file that every fixture reuses
    /// </summary>
    private async Task EnsureSignedInStateAsync()
    {
        await SignedInStateLock.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_signedInStateCreated && File.Exists(SignedInStatePath))
            {
                return;
            }

            var configuration = ConfigurationFactory.Create();
            var loginContext = await Browser.NewContextAsync().ConfigureAwait(false);
            try
            {
                var loginPage = await loginContext.NewPageAsync().ConfigureAwait(false);
                var login = new LoginPage(loginPage);
                await login.GoToAsync(configuration["BaseUrl"]).ConfigureAwait(false);
                await login.LoginAsync(configuration["UserEmail"], configuration["UserSecret"], false).ConfigureAwait(false);
                await Assertions.Expect(loginPage.Locator("#signedInMenu")).ToBeVisibleAsync(new() { Timeout = 10_000 }).ConfigureAwait(false);
                await loginContext.StorageStateAsync(new() { Path = SignedInStatePath }).ConfigureAwait(false);
                _signedInStateCreated = true;
            }
            finally
            {
                await loginContext.CloseAsync().ConfigureAwait(false);
            }
        }
        finally
        {
            SignedInStateLock.Release();
        }
    }

    [OneTimeTearDown]
    public async Task BrowserTearDown()
    {
        await Context.CloseAsync().ConfigureAwait(false);
        Browser = null;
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

    public ILocatorAssertions Expect(ILocator locator) => Assertions.Expect(locator);

    public IPageAssertions Expect(IPage page) => Assertions.Expect(page);
}
