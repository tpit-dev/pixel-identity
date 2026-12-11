using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;

namespace Pixel.Identity.UI.Tests.Helpers;

/// <summary>
/// Deterministic API helpers for seeding and cleaning test entities so fixtures can run independently and repeatedly.
/// </summary>
internal static class TestDataManager
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static async Task DeleteUsersAsync(IAPIRequestContext api, string baseUrl, IEnumerable<string> userEmails)
    {
        var apiBase = baseUrl.TrimEnd('/');
        foreach (var email in userEmails)
        {
            var response = await api.DeleteAsync($"{apiBase}/api/users/{Uri.EscapeDataString(email)}").ConfigureAwait(false);
            AssertDeletedOrNotFound(response, $"user '{email}'");
        }
    }

    public static async Task SeedUsersAsync(IAPIRequestContext api, string baseUrl, IEnumerable<User> users)
    {
        var apiBase = baseUrl.TrimEnd('/');
        foreach (var user in users)
        {
            var response = await api.PostAsync($"{apiBase}/api/users", new APIRequestContextOptions
            {
                DataObject = new
                {
                    email = user.Email,
                    password = user.Password,
                    confirmPassword = user.Password
                }
            }).ConfigureAwait(false);

            if (!response.Ok)
            {
                var body = await response.TextAsync().ConfigureAwait(false);
                Assert.Fail($"Failed to seed user '{user.Email}'. HTTP {response.Status}: {body}");
            }
        }
    }

    public static async Task SeedRolesAsync(IAPIRequestContext api, string baseUrl, IEnumerable<string> roleNames)
    {
        var apiBase = baseUrl.TrimEnd('/');
        await Task.WhenAll(roleNames.Select(async roleName =>
        {
            var response = await api.PostAsync($"{apiBase}/api/roles", new APIRequestContextOptions
            {
                DataObject = new
                {
                    roleId = string.Empty,
                    roleName,
                    claims = Array.Empty<object>()
                }
            }).ConfigureAwait(false);

            if (!response.Ok)
            {
                var body = await response.TextAsync().ConfigureAwait(false);
                Assert.Fail($"Failed to seed role '{roleName}'. HTTP {response.Status}: {body}");
            }
        })).ConfigureAwait(false);
    }

    public static async Task DeleteRolesAsync(IAPIRequestContext api, string baseUrl, IEnumerable<string> roleNames)
    {
        var apiBase = baseUrl.TrimEnd('/');
        foreach (var roleName in roleNames)
        {
            var response = await api.DeleteAsync($"{apiBase}/api/roles/{Uri.EscapeDataString(roleName)}").ConfigureAwait(false);
            AssertDeletedOrNotFound(response, $"role '{roleName}'");
        }
    }

    public static async Task SeedScopesAsync(
        IAPIRequestContext api,
        string baseUrl,
        IEnumerable<(string Name, string Resource, string Description)> scopes)
    {
        var apiBase = baseUrl.TrimEnd('/');
        await Task.WhenAll(scopes.Select(async scope =>
        {
            var response = await api.PostAsync($"{apiBase}/api/scopes", new APIRequestContextOptions
            {
                DataObject = new
                {
                    id = string.Empty,
                    name = scope.Name,
                    displayName = scope.Name,
                    description = scope.Description,
                    resources = new[] { scope.Resource }
                }
            }).ConfigureAwait(false);

            if (!response.Ok)
            {
                var body = await response.TextAsync().ConfigureAwait(false);
                Assert.Fail($"Failed to seed scope '{scope.Name}'. HTTP {response.Status}: {body}");
            }
        })).ConfigureAwait(false);
    }

    public static async Task DeleteScopesAsync(IAPIRequestContext api, string baseUrl, ISet<string> scopeNames)
    {
        if (scopeNames.Count == 0)
        {
            return;
        }

        const int pageSize = 50;
        var apiBase = baseUrl.TrimEnd('/');
        var scopesToDelete = new List<(string Id, string Name)>();
        var currentPage = 1;

        while (true)
        {
            var listResponse = await api.GetAsync($"{apiBase}/api/scopes?currentPage={currentPage}&pageSize={pageSize}").ConfigureAwait(false);
            if (!listResponse.Ok)
            {
                var body = await listResponse.TextAsync().ConfigureAwait(false);
                Assert.Fail($"Failed to query scopes for cleanup (page {currentPage}). HTTP {listResponse.Status}: {body}");
            }

            var json = await listResponse.TextAsync().ConfigureAwait(false);
            var pagedScopes = JsonSerializer.Deserialize<PagedScopesDto>(json, JsonOptions);
            if (pagedScopes?.Items is null || pagedScopes.Items.Count == 0)
            {
                break;
            }

            foreach (var scope in pagedScopes.Items)
            {
                if (!string.IsNullOrEmpty(scope.Name) && scopeNames.Contains(scope.Name) && !string.IsNullOrEmpty(scope.Id))
                {
                    scopesToDelete.Add((scope.Id, scope.Name));
                }
            }

            if ((pagedScopes.PageCount > 0 && currentPage >= pagedScopes.PageCount) || pagedScopes.Items.Count < pageSize)
            {
                break;
            }

            currentPage++;
        }

        foreach (var (id, name) in scopesToDelete)
        {
            var deleteResponse = await api.DeleteAsync($"{apiBase}/api/scopes/{Uri.EscapeDataString(id)}").ConfigureAwait(false);
            AssertDeletedOrNotFound(deleteResponse, $"scope '{name}'");
        }
    }

    public static async Task<int> GetTotalCountAsync(IAPIRequestContext api, string baseUrl, string resourcePath)
    {
        var apiBase = baseUrl.TrimEnd('/');
        var response = await api.GetAsync($"{apiBase}/{resourcePath.TrimStart('/')}?currentPage=1&pageSize=1").ConfigureAwait(false);
        if (!response.Ok)
        {
            var body = await response.TextAsync().ConfigureAwait(false);
            Assert.Fail($"Failed to query total count for '{resourcePath}'. HTTP {response.Status}: {body}");
        }

        var json = await response.TextAsync().ConfigureAwait(false);
        var paged = JsonSerializer.Deserialize<PagedCountDto>(json, JsonOptions);
        return paged?.ItemsCount ?? 0;
    }

    public static async Task DeleteApplicationsAsync(IAPIRequestContext api, string baseUrl, IEnumerable<string> clientIds)
    {
        var apiBase = baseUrl.TrimEnd('/');
        foreach (var clientId in clientIds)
        {
            var response = await api.DeleteAsync($"{apiBase}/api/applications/{Uri.EscapeDataString(clientId)}").ConfigureAwait(false);
            AssertDeletedOrNotFound(response, $"application '{clientId}'");
        }
    }

    private static void AssertDeletedOrNotFound(IAPIResponse response, string entityDescription)
    {
        Assert.That(
            response.Ok || response.Status == 404,
            Is.True,
            $"Unexpected HTTP {response.Status} ({response.StatusText}) while cleaning up {entityDescription}.");
    }

    private sealed class PagedCountDto
    {
        public int ItemsCount { get; set; }
    }

    private sealed class PagedScopesDto
    {
        public List<ScopeItemDto> Items { get; set; }
        public int PageCount { get; set; }
    }

    private sealed class ScopeItemDto
    {
        public string Id { get; set; }
        public string Name { get; set; }
    }
}
