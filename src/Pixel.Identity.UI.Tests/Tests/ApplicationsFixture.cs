using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NUnit.Framework;
using Pixel.Identity.UI.Tests.ComponentModels;
using Pixel.Identity.UI.Tests.Helpers;
using Pixel.Identity.UI.Tests.NUnit;
using Pixel.Identity.UI.Tests.PageModels.Applications;

namespace Pixel.Identity.UI.Tests;

[TestFixture, Order(60)]
internal class ApplicationsFixture : PageSessionTest
{
    private readonly string _baseUrl;

    /// <summary>
    /// constructor
    /// </summary>
    public ApplicationsFixture()
    {
        _baseUrl = ConfigurationFactory.Create()["BaseUrl"];
    }


    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        // Session cookies come from the shared storage state, so no login is needed here
        await Page.GotoAsync(_baseUrl);
        await Expect(Page.Locator("#signedInMenu")).ToBeVisibleAsync(new() { Timeout = 15_000 });
        await CleanupTestApplicationsAsync();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        await CleanupTestApplicationsAsync();
    }

    private async Task CleanupTestApplicationsAsync()
    {
        var api = await CreateAdminApiContextAsync(Page);
        try
        {
            await TestDataManager.DeleteApplicationsAsync(
                api,
                _baseUrl,
                ApplicationCollection.GetAllApplications().Select(a => a.ClientId));
        }
        finally
        {
            await api.DisposeAsync();
        }
    }

    /// <summary>
    /// Validate that can not add application without required details
    /// </summary>
    /// <returns></returns>
    [Test, Order(25)]    
    public async Task Test_That_Can_Not_Create_Application_Without_Required_Details()
    {
        var application = new Application
        {
            FromTemplate = "Authorization Code Flow"
        };
        var listApplicationsPage = new ListApplicationsPage(Page);
        await listApplicationsPage.GoToAsync();
        var addApplicationPage = new AddApplicationPage(Page);
        await addApplicationPage.GoToAsync();
        await addApplicationPage.ApplyPreset(application.FromTemplate);
        await Page.Locator("button[type='submit']").ClickAsync();
        // Match the message text directly; it is rendered in a container that has no stable selector
        await Expect(Page.GetByText("'Client Id' must not be empty.", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(Page.GetByText("'Display Name' must not be empty.", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(Page.Locator("div.validation-message").Nth(0)).ToHaveTextAsync("RedirectUris is required for Authorization Code Flow");
        await Expect(Page.Locator("div.validation-message").Nth(1)).ToHaveTextAsync("PostLogoutRedirectUris is required for Authorization Code Flow");
    }

    /// <summary>
    /// Validate that can add new application   
    /// </summary>
    /// <returns></returns>
    [Test, Order(30)]
    [TestCaseSource(typeof(ApplicationCollection), nameof(ApplicationCollection.GetAllApplications))]
    public async Task Test_That_Can_Create_New_Application(Application application)
    {
        var listApplicationsPage = new ListApplicationsPage(Page);
        await listApplicationsPage.GoToAsync();
        var addApplicationPage = new AddApplicationPage(Page);
        await addApplicationPage.GoToAsync();
        await addApplicationPage.AddApplication(application);
        await Expect(Page).ToHaveURLAsync(new Regex(".*/applications/list"));
    }


    /// <summary>
    /// Verify that it is not possible to add a duplicate application
    /// </summary>
    [Test, Order(35)]
    public async Task Test_That_Can_Not_Create_Duplicate_Application()
    {
        var application = ApplicationCollection.GetAllApplications().First();
        var listApplicationsPage = new ListApplicationsPage(Page);
        await listApplicationsPage.GoToAsync();
        var addApplicationPage = new AddApplicationPage(Page);
        await addApplicationPage.GoToAsync();
        await addApplicationPage.ApplyPreset(application.FromTemplate);
        await addApplicationPage.SetClientId(application.ClientId);
        await addApplicationPage.SetDisplayName(application.DisplayName);
        await addApplicationPage.AddRedirectUri(application.RedirectUris);
        await addApplicationPage.AddPostLogoutRedirectUri(application.PostLogoutRedirectUris);
        await Page.Locator("button[type='submit']").ClickAsync();
        await new DialogComponent(Page).ExpectErrorContainingAsync($"An application already exists with client ID {application.ClientId}");
    }

    /// <summary>
    /// Verify that it is possible to search for applications
    /// </summary>
    /// <param name="searchFilter"></param>
    /// <param name="expectedRowCount"></param>
    /// <returns></returns>
    [Order(60)]
    [TestCase("ui-app-01", 1)]
    [TestCase("ui-app-missing", 0)]
    public async Task Test_That_Can_Search_Applications(string searchFilter, int expectedRowCount)
    {
        var listApplicationsPage = new ListApplicationsPage(Page);
        await listApplicationsPage.GoToAsync();
        await listApplicationsPage.SearchAsync(searchFilter);
        await Expect(listApplicationsPage.Rows).ToHaveCountAsync(expectedRowCount);
        await Expect(Page).ToHaveURLAsync(new Regex(".*/applications/list"));
    }

    [Test, Order(70)]
    public async Task Test_That_Can_Edit_Application_Details()
    {        
        var listApplicationsPage = new ListApplicationsPage(Page);
        await listApplicationsPage.GoToAsync();
        var canEdit = await listApplicationsPage.EditAsync("ui-app-10");
        Assert.That(canEdit, Is.True);
        var editApplicationPage = new EditApplicationPage(Page);
        await editApplicationPage.SetDisplayName("ui-app-one-zero");
        await editApplicationPage.RemoveRedirectUri(new[] { "http://application-ten/pauth/authentication/login-callback" });
        await editApplicationPage.RemovePostLogoutRedirectUri(new[] { "http://application-ten/pauth/authentication/logout-callback" });
        await editApplicationPage.AddRedirectUri(new[] { "http://application-one-zero/pauth/authentication/login-callback" });
        await editApplicationPage.AddPostLogoutRedirectUri(new[] { "http://application-one-zero/pauth/authentication/logout-callback" });
        await editApplicationPage.AddPermission("address");
        await editApplicationPage.RemovePermission("profile");
        await editApplicationPage.Submit();

        await listApplicationsPage.GoToAsync();
        Assert.That(await listApplicationsPage.EditAsync("ui-app-10"), Is.True);
        await Expect(editApplicationPage.DisplayNameInput).ToHaveValueAsync("ui-app-one-zero");
        var redirectUris = await editApplicationPage.GetRedirectUrisAsync();
        Assert.That(redirectUris, Does.Contain("http://application-one-zero/pauth/authentication/login-callback"));
        Assert.That(redirectUris, Does.Not.Contain("http://application-ten/pauth/authentication/login-callback"));
        var postLogoutRedirectUris = await editApplicationPage.GetPostLogoutRedirectUrisAsync();
        Assert.That(postLogoutRedirectUris, Does.Contain("http://application-one-zero/pauth/authentication/logout-callback"));
        Assert.That(postLogoutRedirectUris, Does.Not.Contain("http://application-ten/pauth/authentication/logout-callback"));
        Assert.That(await editApplicationPage.IsPermissionSelectedAsync("address"), Is.True);
        Assert.That(await editApplicationPage.IsPermissionSelectedAsync("profile"), Is.False);
    }

    [Test, Order(80)]
    public async Task Test_That_Can_Update_JsonWebKey()
    {
        var listApplicationsPage = new ListApplicationsPage(Page);
        await listApplicationsPage.GoToAsync();
        var canEdit = await listApplicationsPage.EditAsync("ui-app-11");
        Assert.That(canEdit, Is.True);
        var editApplicationPage = new EditApplicationPage(Page);

        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var updatedKey = ecdsa.ExportECPrivateKeyPem();
        var originalKey = ApplicationCollection.GetAllApplications()
            .Single(a => a.ClientId == "ui-app-11")
            .JsonWebKeySet;
        Assert.That(
            updatedKey.Replace("\r\n", "\n").Trim(),
            Is.Not.EqualTo(originalKey.Replace("\r\n", "\n").Trim()));

        await editApplicationPage.SetJsonWebKey(updatedKey);
        var response = await Page.RunAndWaitForResponseAsync(
            () => editApplicationPage.Submit(),
            r => r.Url.EndsWith("/api/applications", StringComparison.OrdinalIgnoreCase)
                 && r.Request.Method == "PUT");

        Assert.That(response.Ok, Is.True, $"Expected PUT /api/applications to succeed, got HTTP {response.Status}.");
        using var requestJson = JsonDocument.Parse(response.Request.PostData ?? string.Empty);
        var keyProperty = requestJson.RootElement.EnumerateObject()
            .FirstOrDefault(p => p.Name.Equals("jsonWebKeySet", StringComparison.OrdinalIgnoreCase));
        Assert.That(keyProperty.Name, Is.Not.Null, "PUT /api/applications payload did not include jsonWebKeySet.");
        Assert.That(
            keyProperty.Value.GetString()?.Replace("\r\n", "\n").Trim(),
            Is.EqualTo(updatedKey.Replace("\r\n", "\n").Trim()));
    }

    [Test, Order(90)]
    public async Task Test_That_Can_Add_New_Setting()
    {
        var listApplicationsPage = new ListApplicationsPage(Page);
        await listApplicationsPage.GoToAsync();
        var canEdit = await listApplicationsPage.EditAsync("ui-app-01");
        Assert.That(canEdit, Is.True);
        var editApplicationPage = new EditApplicationPage(Page);
        await editApplicationPage.AddSetting("IdentityToken", "00:05:00");       
        await editApplicationPage.Submit();

        await listApplicationsPage.GoToAsync();
        Assert.That(await listApplicationsPage.EditAsync("ui-app-01"), Is.True);
        await Expect(editApplicationPage.ClientIdInput).ToHaveValueAsync("ui-app-01");
        var settings = await editApplicationPage.GetSettingsAsync();
        Assert.That(settings, Does.Contain("IdentityToken : 00:05:00"));
    }

    [Test, Order(100)]
    public async Task Test_That_Can_Remove_Existing_Setting()
    {
        var listApplicationsPage = new ListApplicationsPage(Page);
        await listApplicationsPage.GoToAsync();
        var canEdit = await listApplicationsPage.EditAsync("ui-app-01");
        Assert.That(canEdit, Is.True);
        var editApplicationPage = new EditApplicationPage(Page);
        await editApplicationPage.RemoveSetting("AccessToken");
        await editApplicationPage.Submit();

        await listApplicationsPage.GoToAsync();
        Assert.That(await listApplicationsPage.EditAsync("ui-app-01"), Is.True);
        await Expect(editApplicationPage.ClientIdInput).ToHaveValueAsync("ui-app-01");
        var settings = await editApplicationPage.GetSettingsAsync();
        Assert.That(settings.Any(s => s.StartsWith("AccessToken", StringComparison.Ordinal)), Is.False);
    }

    [Test, Order(110)]
    public async Task Test_That_Can_Add_Custom_Scope()
    {
        var listApplicationsPage = new ListApplicationsPage(Page);
        await listApplicationsPage.GoToAsync();
        var canEdit = await listApplicationsPage.EditAsync("ui-app-10");
        Assert.That(canEdit, Is.True);
        var editApplicationPage = new EditApplicationPage(Page);
        Assert.That(await editApplicationPage.TryAddScope("Offline Access"), Is.True);
        await editApplicationPage.Submit();

        await listApplicationsPage.GoToAsync();
        Assert.That(await listApplicationsPage.EditAsync("ui-app-10"), Is.True);
        await Expect(editApplicationPage.ClientIdInput).ToHaveValueAsync("ui-app-10");
        Assert.That(await editApplicationPage.IsPermissionSelectedAsync("offline_access"), Is.True);
    }

    /// <summary>
    /// Verify that it is possible to delete an existing application
    /// </summary>
    /// <param name="clientId"></param>
    /// <returns></returns>
    [Order(120)]
    [TestCase("ui-app-01")]
    public async Task Test_That_Can_Delete_Applications(string clientId)
    {
        var listApplicationsPage = new ListApplicationsPage(Page);
        await listApplicationsPage.GoToAsync();
        var deleted = await listApplicationsPage.DeleteAsync(clientId);
        Assert.That(deleted, Is.True);
        await listApplicationsPage.SearchAsync(string.Empty);
        await listApplicationsPage.SearchAsync(clientId);
        await Expect(listApplicationsPage.Rows).ToHaveCountAsync(0);
        await Expect(Page).ToHaveURLAsync(new Regex(".*/applications/list"));
    }
}

