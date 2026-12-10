using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;
using Pixel.Identity.UI.Tests.Helpers;
using Pixel.Identity.UI.Tests.PageModels;

namespace Pixel.Identity.UI.Tests.NUnit;

/// <summary>
/// Base class that pools Playwright and browser instances across parallel test fixtures
/// and provides authenticated admin API access for deterministic test data setup and cleanup.
/// </summary>
internal abstract class PlaywrightBrowserBase
{
    private sealed record PlaywrightWorker(IPlaywright Playwright, IBrowserType BrowserType, IBrowser Browser);

    public static string BrowserName => (Environment.GetEnvironmentVariable("BROWSER") ?? Microsoft.Playwright.BrowserType.Chromium).ToLower();

    private static readonly ConcurrentBag<PlaywrightWorker> WorkerPool = new();
    private static readonly ConcurrentBag<PlaywrightWorker> AllWorkers = new();

    protected static readonly string SignedInStatePath = Path.Combine(AppContext.BaseDirectory, "signed-in-state.json");
    private static readonly SemaphoreSlim SignedInStateLock = new(1, 1);
    private static bool _signedInStateCreated;
    private static string _adminAccessToken;
    private static string _oidcOrigin;
    private static string _oidcSessionStorageKey;
    private static string _oidcSessionStorageValue;

    private PlaywrightWorker _worker;

    public IPlaywright Playwright { get; private set; }

    public IBrowserType BrowserType { get; private set; }

    public IBrowser Browser { get; internal set; }

    [OneTimeSetUp]
    public async Task BrowserBaseSetup()
    {
        _worker = await RentWorkerAsync().ConfigureAwait(false);
        Playwright = _worker.Playwright;
        BrowserType = _worker.BrowserType;
        Browser = _worker.Browser;
    }

    [OneTimeTearDown]
    public void BrowserBaseTearDown()
    {
        if (_worker is not null)
        {
            if (_worker.Browser.IsConnected)
            {
                WorkerPool.Add(_worker);
            }

            _worker = null;
            Playwright = null;
            BrowserType = null;
            Browser = null;
        }
    }

    private static async Task<PlaywrightWorker> RentWorkerAsync()
    {
        while (WorkerPool.TryTake(out var pooledWorker))
        {
            if (pooledWorker.Browser.IsConnected)
            {
                return pooledWorker;
            }
        }

        var playwright = await Microsoft.Playwright.Playwright.CreateAsync().ConfigureAwait(false);
        var browserType = playwright[BrowserName];
        Assert.That(browserType, Is.Not.Null, $"The requested browser ({BrowserName}) could not be found - make sure your BROWSER env variable is set correctly.");
        var browser = await browserType.LaunchAsync(new()
        {
            Headless = Environment.GetEnvironmentVariable("HEADED") != "1"
        }).ConfigureAwait(false);

        var worker = new PlaywrightWorker(playwright, browserType, browser);
        AllWorkers.Add(worker);
        return worker;
    }

    internal static async Task DisposeSharedResourcesAsync()
    {
        while (WorkerPool.TryTake(out _))
        {
        }

        while (AllWorkers.TryTake(out var worker))
        {
            try
            {
                await worker.Browser.CloseAsync().ConfigureAwait(false);
            }
            catch (PlaywrightException)
            {
                // Ignore close errors during assembly teardown
            }

            worker.Playwright.Dispose();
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
            var loginContext = await Browser.NewContextAsync(new BrowserNewContextOptions
            {
                ReducedMotion = ReducedMotion.Reduce
            }).ConfigureAwait(false);
            try
            {
                var loginPage = await loginContext.NewPageAsync().ConfigureAwait(false);
                var login = new LoginPage(loginPage);
                await login.GoToAsync(configuration["BaseUrl"]).ConfigureAwait(false);
                await login.LoginAsync(configuration["UserEmail"], configuration["UserSecret"], false).ConfigureAwait(false);
                await Assertions.Expect(loginPage.Locator("#signedInMenu")).ToBeVisibleAsync(new() { Timeout = 15_000 }).ConfigureAwait(false);
                var oidcEntry = await ExtractOidcSessionEntryFromPageAsync(loginPage).ConfigureAwait(false);
                Assert.That(oidcEntry?.AccessToken, Is.Not.Null.And.Not.Empty, "Failed to acquire OIDC access token from sessionStorage during admin sign-in.");
                _adminAccessToken = oidcEntry.AccessToken;
                _oidcOrigin = oidcEntry.Origin;
                _oidcSessionStorageKey = oidcEntry.Key;
                _oidcSessionStorageValue = oidcEntry.Value;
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

    protected static async Task InjectOidcSessionStorageAsync(IBrowserContext context)
    {
        if (string.IsNullOrEmpty(_oidcOrigin) || string.IsNullOrEmpty(_oidcSessionStorageKey) || string.IsNullOrEmpty(_oidcSessionStorageValue))
        {
            return;
        }

        var originJson = JsonSerializer.Serialize(_oidcOrigin);
        var keyJson = JsonSerializer.Serialize(_oidcSessionStorageKey);
        var valueJson = JsonSerializer.Serialize(_oidcSessionStorageValue);

        await context.AddInitScriptAsync($@"(() => {{
            if (window.location.origin === {originJson} && !sessionStorage.getItem({keyJson})) {{
                sessionStorage.setItem({keyJson}, {valueJson});
            }}
        }})();").ConfigureAwait(false);
    }

    private sealed class OidcSessionEntry
    {
        public string Origin { get; set; }
        public string Key { get; set; }
        public string Value { get; set; }
        public string AccessToken { get; set; }
    }

    private static async Task<OidcSessionEntry> ExtractOidcSessionEntryFromPageAsync(IPage page)
    {
        return await page.EvaluateAsync<OidcSessionEntry>(@"() => {
            const key = Object.keys(sessionStorage).find(k => k.startsWith('oidc.user:'));
            if (!key) return null;
            const value = sessionStorage.getItem(key);
            if (!value) return null;
            const data = JSON.parse(value);
            return {
                origin: window.location.origin,
                key: key,
                value: value,
                accessToken: data?.access_token ?? null
            };
        }").ConfigureAwait(false);
    }

    protected static async Task<string> ExtractAccessTokenFromPageAsync(IPage page)
    {
        return (await ExtractOidcSessionEntryFromPageAsync(page).ConfigureAwait(false))?.AccessToken;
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
