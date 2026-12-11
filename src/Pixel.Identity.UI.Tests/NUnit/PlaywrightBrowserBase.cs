using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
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

    private static readonly TimeSpan SessionRefreshMargin = TimeSpan.FromSeconds(60);
    private static readonly SemaphoreSlim SignedInStateLock = new(1, 1);
    private static string _signedInStorageStateJson;
    private static string _adminAccessToken;
    private static DateTimeOffset _adminSessionExpiresAtUtc = DateTimeOffset.MinValue;
    private static string _oidcOrigin;
    private static string _oidcSessionStorageKey;
    private static string _oidcSessionStorageValue;

    protected static string SignedInStorageStateJson => _signedInStorageStateJson;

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
        try
        {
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
        catch
        {
            playwright.Dispose();
            throw;
        }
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
            catch
            {
                // Ignore close errors during assembly teardown so all remaining workers are cleaned up
            }

            try
            {
                worker.Playwright.Dispose();
            }
            catch
            {
                // Ignore dispose errors during assembly teardown
            }
        }

        _signedInStorageStateJson = null;
        _adminAccessToken = null;
        _adminSessionExpiresAtUtc = DateTimeOffset.MinValue;
        _oidcOrigin = null;
        _oidcSessionStorageKey = null;
        _oidcSessionStorageValue = null;
    }

    private static bool IsSessionValid(DateTimeOffset expiresAtUtc)
    {
        return expiresAtUtc == DateTimeOffset.MaxValue
            || DateTimeOffset.UtcNow + SessionRefreshMargin < expiresAtUtc;
    }

    private static bool IsCachedSessionValid()
    {
        return !string.IsNullOrEmpty(_signedInStorageStateJson)
            && !string.IsNullOrEmpty(_adminAccessToken)
            && !string.IsNullOrEmpty(_oidcOrigin)
            && !string.IsNullOrEmpty(_oidcSessionStorageKey)
            && !string.IsNullOrEmpty(_oidcSessionStorageValue)
            && IsSessionValid(_adminSessionExpiresAtUtc);
    }

    private static DateTimeOffset ResolveExpiryUtc(OidcSessionEntry oidcEntry)
    {
        return oidcEntry?.ExpiresAt is long expiresAt && expiresAt > 0
            ? DateTimeOffset.FromUnixTimeSeconds(expiresAt)
            : DateTimeOffset.MaxValue;
    }

    /// <summary>
    /// Log in as admin, keep cookies/storage state in memory, and cache the OIDC session until it nears expiry.
    /// </summary>
    protected async Task EnsureSignedInStateAsync()
    {
        await SignedInStateLock.WaitAsync().ConfigureAwait(false);
        try
        {
            if (IsCachedSessionValid())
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
                var storageStateJson = await loginContext.StorageStateAsync().ConfigureAwait(false);
                _signedInStorageStateJson = storageStateJson;
                _adminAccessToken = oidcEntry.AccessToken;
                _adminSessionExpiresAtUtc = ResolveExpiryUtc(oidcEntry);
                _oidcOrigin = oidcEntry.Origin;
                _oidcSessionStorageKey = oidcEntry.Key;
                _oidcSessionStorageValue = oidcEntry.Value;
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
        string origin;
        string key;
        string value;
        await SignedInStateLock.WaitAsync().ConfigureAwait(false);
        try
        {
            origin = _oidcOrigin;
            key = _oidcSessionStorageKey;
            value = _oidcSessionStorageValue;
        }
        finally
        {
            SignedInStateLock.Release();
        }

        if (string.IsNullOrEmpty(origin) || string.IsNullOrEmpty(key) || string.IsNullOrEmpty(value))
        {
            return;
        }

        var originJson = JsonSerializer.Serialize(origin);
        var keyJson = JsonSerializer.Serialize(key);
        var valueJson = JsonSerializer.Serialize(value);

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
        public long? ExpiresAt { get; set; }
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
                accessToken: data?.access_token ?? null,
                expiresAt: typeof data?.expires_at === 'number' ? data.expires_at : null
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
                var oidcEntry = await ExtractOidcSessionEntryFromPageAsync(activePage).ConfigureAwait(false);
                if (!string.IsNullOrEmpty(oidcEntry?.AccessToken))
                {
                    var expiresAtUtc = ResolveExpiryUtc(oidcEntry);
                    if (IsSessionValid(expiresAtUtc))
                    {
                        await SignedInStateLock.WaitAsync().ConfigureAwait(false);
                        try
                        {
                            if (!string.Equals(_adminAccessToken, oidcEntry.AccessToken, StringComparison.Ordinal))
                            {
                                _signedInStorageStateJson = await activePage.Context.StorageStateAsync().ConfigureAwait(false);
                                _adminAccessToken = oidcEntry.AccessToken;
                                _adminSessionExpiresAtUtc = expiresAtUtc;
                                _oidcOrigin = oidcEntry.Origin;
                                _oidcSessionStorageKey = oidcEntry.Key;
                                _oidcSessionStorageValue = oidcEntry.Value;
                            }
                        }
                        finally
                        {
                            SignedInStateLock.Release();
                        }

                        return oidcEntry.AccessToken;
                    }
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
