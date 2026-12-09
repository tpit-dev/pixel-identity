using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;
using Pixel.Identity.UI.Tests.Helpers;
using Pixel.Identity.UI.Tests.PageModels;

namespace Pixel.Identity.UI.Tests.NUnit;

/// <summary>
/// Base class that shares a single Playwright and Chromium browser instance across all test fixtures
/// and provides authenticated admin API access for deterministic test data setup and cleanup.
/// </summary>
internal abstract class PlaywrightBrowserBase
{
    public static string BrowserName => (Environment.GetEnvironmentVariable("BROWSER") ?? Microsoft.Playwright.BrowserType.Chromium).ToLower();

    private static readonly Task<IPlaywright> PlaywrightTask = Microsoft.Playwright.Playwright.CreateAsync();

    private static readonly SemaphoreSlim SharedBrowserLock = new(1, 1);
    private static IBrowser _sharedBrowser;

    protected static readonly string SignedInStatePath = Path.Combine(AppContext.BaseDirectory, "signed-in-state.json");
    private static readonly SemaphoreSlim SignedInStateLock = new(1, 1);
    private static bool _signedInStateCreated;
    private static string _adminAccessToken;

    public IPlaywright Playwright { get; private set; }

    public IBrowserType BrowserType { get; private set; }

    public IBrowser Browser { get; internal set; }

    [OneTimeSetUp]
    public async Task BrowserBaseSetup()
    {
        Playwright = await PlaywrightTask.ConfigureAwait(false);
        BrowserType = Playwright[BrowserName];
        Assert.That(BrowserType, Is.Not.Null, $"The requested browser ({BrowserName}) could not be found - make sure your BROWSER env variable is set correctly.");
        Browser = await GetOrLaunchBrowserAsync().ConfigureAwait(false);
    }

    private async Task<IBrowser> GetOrLaunchBrowserAsync()
    {
        if (_sharedBrowser is { IsConnected: true })
        {
            return _sharedBrowser;
        }

        await SharedBrowserLock.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_sharedBrowser is not { IsConnected: true })
            {
                _sharedBrowser = await BrowserType.LaunchAsync(new()
                {
                    Headless = Environment.GetEnvironmentVariable("HEADED") != "1"
                }).ConfigureAwait(false);
            }

            return _sharedBrowser;
        }
        finally
        {
            SharedBrowserLock.Release();
        }
    }

    internal static async Task DisposeSharedResourcesAsync()
    {
        if (_sharedBrowser is not null)
        {
            await _sharedBrowser.CloseAsync().ConfigureAwait(false);
            _sharedBrowser = null;
        }

        if (PlaywrightTask.IsCompletedSuccessfully)
        {
            PlaywrightTask.Result.Dispose();
        }
    }

    /// <summary>
    /// Log in once as admin for the whole test run, persist cookies/storage state, and cache the OIDC access token.
    /// </summary>
    protected async Task EnsureSignedInStateAsync()
    {
        await SignedInStateLock.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_signedInStateCreated && File.Exists(SignedInStatePath) && !string.IsNullOrEmpty(_adminAccessToken))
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
                await Assertions.Expect(loginPage.Locator("#signedInMenu")).ToBeVisibleAsync(new() { Timeout = 15_000 }).ConfigureAwait(false);
                _adminAccessToken = await ExtractAccessTokenFromPageAsync(loginPage).ConfigureAwait(false);
                Assert.That(_adminAccessToken, Is.Not.Null.And.Not.Empty, "Failed to acquire OIDC access token from sessionStorage during admin sign-in.");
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

    protected static async Task<string> ExtractAccessTokenFromPageAsync(IPage page)
    {
        return await page.EvaluateAsync<string>(@"() => {
            const key = Object.keys(sessionStorage).find(k => k.startsWith('oidc.user:'));
            if (!key) return null;
            const data = JSON.parse(sessionStorage.getItem(key));
            return data?.access_token ?? null;
        }").ConfigureAwait(false);
    }

    protected async Task<string> GetAdminAccessTokenAsync(IPage activePage = null)
    {
        if (activePage is not null)
        {
            try
            {
                var pageToken = await ExtractAccessTokenFromPageAsync(activePage).ConfigureAwait(false);
                if (!string.IsNullOrEmpty(pageToken))
                {
                    _adminAccessToken = pageToken;
                    return pageToken;
                }
            }
            catch (PlaywrightException)
            {
                // Page may not be on an origin with sessionStorage access yet; fall back to cached admin token
            }
        }

        await EnsureSignedInStateAsync().ConfigureAwait(false);
        Assert.That(_adminAccessToken, Is.Not.Null.And.Not.Empty, "Admin access token is unavailable.");
        return _adminAccessToken;
    }

    protected async Task<IAPIRequestContext> CreateAdminApiContextAsync(IPage activePage = null)
    {
        var token = await GetAdminAccessTokenAsync(activePage).ConfigureAwait(false);
        return await Playwright.APIRequest.NewContextAsync(new APIRequestNewContextOptions
        {
            ExtraHTTPHeaders = new Dictionary<string, string>
            {
                ["Authorization"] = $"Bearer {token}"
            }
        }).ConfigureAwait(false);
    }

    public ILocatorAssertions Expect(ILocator locator) => Assertions.Expect(locator);

    public IPageAssertions Expect(IPage page) => Assertions.Expect(page);
}
