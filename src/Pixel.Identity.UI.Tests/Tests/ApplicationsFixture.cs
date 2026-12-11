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
    private int _baselineApplicationCount;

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
        _baselineApplicationCount = await GetApplicationTotalCountAsync();
    }

    private async Task<int> GetApplicationTotalCountAsync()
    {
        var api = await CreateAdminApiContextAsync(Page);
        try
        {
            return await TestDataManager.GetTotalCountAsync(api, _baseUrl, "api/applications");
        }
        finally
        {
            await api.DisposeAsync();
        }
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
    /// Verify that it is possible to open add application page by clicking on + icon on list application page
    /// </summary>
    /// <returns></returns>
    [Test, Order(10)]
    public async Task Test_That_Can_Open_AddNew_Page()
    {
        var listApplicationsPage = new ListApplicationsPage(Page);
        await listApplicationsPage.GoToAsync();
        await listApplicationsPage.AddNew();
        await Expect(Page).ToHaveURLAsync(new Regex(".*/applications/new"));
    }

    /// <summary>
    /// Verify that it is not possible to navigate to next page when table doesn't have
    /// enough rows.
    /// </summary>
    /// <returns></returns>
    [Test, Order(15)]
    public async Task Test_That_Can_Not_NavigateToNext_When_Only_Single_Page_Available()
    {
        Assume.That(_baselineApplicationCount, Is.LessThanOrEqualTo(10), "Store already has more than one page of applications.");
        var listApplicationsPage = new ListApplicationsPage(Page);
        await listApplicationsPage.GoToAsync();
        await Expect(listApplicationsPage.Rows).ToHaveCountAsync(_baselineApplicationCount);
        await Expect(listApplicationsPage.NextPageButton).ToBeDisabledAsync();
        await Expect(Page).ToHaveURLAsync(new Regex(".*/applications/list"));
    }

    /// <summary>
    /// Verify that it is not possible to navigate to previous page when current page is first page
    /// </summary>
    /// <returns></returns>
    [Test, Order(20)]
    public async Task Test_That_Can_Not_NavigateToPrevious_When_Currently_On_First_Page()
    {
        var listApplicationsPage = new ListApplicationsPage(Page);
        await listApplicationsPage.GoToAsync();
        await Expect(listApplicationsPage.PreviousPageButton).ToBeDisabledAsync();
        await Expect(Page).ToHaveURLAsync(new Regex(".*/applications/list"));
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
    /// Verify that it is possible to navigate to next page when there is more than 1 page available
    /// </summary>
    /// <returns></returns>
    [Test, Order(40)]
    public async Task Test_That_Can_NavigateToNext_When_Multiple_Pages_Are_Available()
    {
        var expectedSecondPageCount = Math.Min(_baselineApplicationCount + ApplicationCollection.GetAllApplications().Count() - 10, 10);
        var listApplicationsPage = new ListApplicationsPage(Page);
        await listApplicationsPage.GoToAsync();
        await Expect(listApplicationsPage.Rows).ToHaveCountAsync(10);
        await Expect(listApplicationsPage.NextPageButton).ToBeEnabledAsync();
        await listApplicationsPage.NavigateToNextAsync();
        await Expect(listApplicationsPage.Rows).ToHaveCountAsync(expectedSecondPageCount);
        await Expect(Page).ToHaveURLAsync(new Regex(".*/applications/list"));
    }

    /// <summary>
    /// Verify that it is possible to navigate to previous page when current page is not first page
    /// </summary>
    /// <returns></returns>
    [Test, Order(45)]
    public async Task Test_That_Can_NavigateToPrevious_If_Not_On_First_Page()
    {
        var expectedSecondPageCount = Math.Min(_baselineApplicationCount + ApplicationCollection.GetAllApplications().Count() - 10, 10);
        var listApplicationsPage = new ListApplicationsPage(Page);
        await listApplicationsPage.GoToAsync();     
        await Expect(listApplicationsPage.Rows).ToHaveCountAsync(10);
        await listApplicationsPage.NavigateToNextAsync();       
        await Expect(listApplicationsPage.Rows).ToHaveCountAsync(expectedSecondPageCount);
        await Expect(listApplicationsPage.PreviousPageButton).ToBeEnabledAsync();
        await listApplicationsPage.NavigateToPreviousAsync();      
        await Expect(listApplicationsPage.Rows).ToHaveCountAsync(10);
        await Expect(Page).ToHaveURLAsync(new Regex(".*/applications/list"));
    }

    /// <summary>
    /// Verify that it is possible to change page size
    /// </summary>
    /// <param name="pageSize"></param>
    /// <returns></returns>
    [Order(50)]
    [TestCase("20")]
    [TestCase("10")]
    public async Task Test_That_Can_ChangePageSize(string pageSize)
    {
        var expectedCount = Math.Min(_baselineApplicationCount + ApplicationCollection.GetAllApplications().Count(), int.Parse(pageSize));
        var listApplicationsPage = new ListApplicationsPage(Page);
        await listApplicationsPage.GoToAsync();
        await listApplicationsPage.SetPageSizeAsync(pageSize);
        await Expect(listApplicationsPage.Rows).ToHaveCountAsync(expectedCount);
        await Expect(Page).ToHaveURLAsync(new Regex(".*/applications/list"));
    }

    /// <summary>
    /// Verify that it is possible to search for applications
    /// </summary>
    /// <param name="searchFilter"></param>
    /// <param name="pageSize"></param>
    /// <param name="expectedRowCount"></param>
    /// <returns></returns>
    [Order(60)]
    [TestCase("1", "10", 3)]
    [TestCase("2", "10", 1)]
    [TestCase("application", "20", 11)]
    [TestCase("application-1", "10", 2)]
    [TestCase("application", "10", 10)]
    public async Task Test_That_Can_Search_Applications(string searchFilter, string pageSize, int expectedRowCount)
    {
        var listApplicationsPage = new ListApplicationsPage(Page);
        await listApplicationsPage.GoToAsync();
        await listApplicationsPage.SetPageSizeAsync(pageSize);
        await listApplicationsPage.SearchAsync(searchFilter);
        await Expect(listApplicationsPage.Rows).ToHaveCountAsync(expectedRowCount);
        await Expect(Page).ToHaveURLAsync(new Regex(".*/applications/list"));
    }

    [Test, Order(70)]
    public async Task Test_That_Can_Edit_Application_Details()
    {        
        var listApplicationsPage = new ListApplicationsPage(Page);
        await listApplicationsPage.GoToAsync();
        var canEdit = await listApplicationsPage.EditAsync("application-10");
        Assert.That(canEdit, Is.True);
        var editApplicationPage = new EditApplicationPage(Page);
        await editApplicationPage.SetDisplayName("application-one-zero");
        await editApplicationPage.RemoveRedirectUri(new[] { "http://application-ten/pauth/authentication/login-callback" });
        await editApplicationPage.RemovePostLogoutRedirectUri(new[] { "http://application-ten/pauth/authentication/logout-callback" });
        await editApplicationPage.AddRedirectUri(new[] { "http://application-one-zero/pauth/authentication/login-callback" });
        await editApplicationPage.AddPostLogoutRedirectUri(new[] { "http://application-one-zero/pauth/authentication/logout-callback" });
        await editApplicationPage.AddPermission("address");
        await editApplicationPage.RemovePermission("profile");
        await editApplicationPage.Submit();

        await listApplicationsPage.GoToAsync();
        Assert.That(await listApplicationsPage.EditAsync("application-10"), Is.True);
        await Expect(editApplicationPage.DisplayNameInput).ToHaveValueAsync("application-one-zero");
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
        var canEdit = await listApplicationsPage.EditAsync("application-11");
        Assert.That(canEdit, Is.True);
        var editApplicationPage = new EditApplicationPage(Page);

        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var updatedKey = ecdsa.ExportECPrivateKeyPem();
        var originalKey = ApplicationCollection.GetAllApplications()
            .Single(a => a.ClientId == "application-11")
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
        var canEdit = await listApplicationsPage.EditAsync("application-01");
        Assert.That(canEdit, Is.True);
        var editApplicationPage = new EditApplicationPage(Page);
        await editApplicationPage.AddSetting("IdentityToken", "00:05:00");       
        await editApplicationPage.Submit();

        await listApplicationsPage.GoToAsync();
        Assert.That(await listApplicationsPage.EditAsync("application-01"), Is.True);
        await Expect(editApplicationPage.ClientIdInput).ToHaveValueAsync("application-01");
        var settings = await editApplicationPage.GetSettingsAsync();
        Assert.That(settings, Does.Contain("IdentityToken : 00:05:00"));
    }

    [Test, Order(100)]
    public async Task Test_That_Can_Remove_Existing_Setting()
    {
        var listApplicationsPage = new ListApplicationsPage(Page);
        await listApplicationsPage.GoToAsync();
        var canEdit = await listApplicationsPage.EditAsync("application-01");
        Assert.That(canEdit, Is.True);
        var editApplicationPage = new EditApplicationPage(Page);
        await editApplicationPage.RemoveSetting("AccessToken");
        await editApplicationPage.Submit();

        await listApplicationsPage.GoToAsync();
        Assert.That(await listApplicationsPage.EditAsync("application-01"), Is.True);
        await Expect(editApplicationPage.ClientIdInput).ToHaveValueAsync("application-01");
        var settings = await editApplicationPage.GetSettingsAsync();
        Assert.That(settings.Any(s => s.StartsWith("AccessToken", StringComparison.Ordinal)), Is.False);
    }

    [Test, Order(110)]
    public async Task Test_That_Can_Add_Custom_Scope()
    {
        var listApplicationsPage = new ListApplicationsPage(Page);
        await listApplicationsPage.GoToAsync();
        var canEdit = await listApplicationsPage.EditAsync("application-10");
        Assert.That(canEdit, Is.True);
        var editApplicationPage = new EditApplicationPage(Page);
        Assert.That(await editApplicationPage.TryAddScope("Offline Access"), Is.True);
        await editApplicationPage.Submit();

        await listApplicationsPage.GoToAsync();
        Assert.That(await listApplicationsPage.EditAsync("application-10"), Is.True);
        await Expect(editApplicationPage.ClientIdInput).ToHaveValueAsync("application-10");
        Assert.That(await editApplicationPage.IsPermissionSelectedAsync("offline_access"), Is.True);
    }

    /// <summary>
    /// Verify that it is possible to delete existing applications
    /// </summary>
    /// <param name="scope"></param>
    /// <returns></returns>
    [Order(120)]
    [TestCaseSource(typeof(ApplicationCollection), nameof(ApplicationCollection.GetAllApplications))]
    public async Task Test_That_Can_Delete_Applications(Application application)
    {
        var listApplicationsPage = new ListApplicationsPage(Page);
        await listApplicationsPage.GoToAsync();
        await listApplicationsPage.SetPageSizeAsync("10");
        var deleted = await listApplicationsPage.DeleteAsync(application.ClientId);
        Assert.That(deleted, Is.True);
        await listApplicationsPage.SearchAsync(string.Empty);
        await listApplicationsPage.SearchAsync(application.ClientId);
        await Expect(listApplicationsPage.Rows).ToHaveCountAsync(0);
        await Expect(Page).ToHaveURLAsync(new Regex(".*/applications/list"));
    }
}

