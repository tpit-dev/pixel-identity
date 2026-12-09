using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;
using Pixel.Identity.UI.Tests.ComponentModels;
using Pixel.Identity.UI.Tests.Helpers;
using Pixel.Identity.UI.Tests.NUnit;
using Pixel.Identity.UI.Tests.PageModels;
using Pixel.Identity.UI.Tests.PageModels.Users;

namespace Pixel.Identity.UI.Tests;

[TestFixture, Order(35)]
internal class UsersFixture : PageSessionTest
{
    private readonly string _baseUrl;

    public UsersFixture()
    {
        _baseUrl = ConfigurationFactory.Create()["BaseUrl"];
    }

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        // Session cookies come from the shared storage state, so no login is needed here
        await Page.GotoAsync(_baseUrl);
        await Expect(Page.Locator("#signedInMenu")).ToBeVisibleAsync();

        // Ensure fixture test users exist so UsersFixture can run independently of RegisterFixture
        await SeedTestUsersAsync();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        await CleanupTestUsersAsync();
    }

    private async Task SeedTestUsersAsync()
    {
        var token = await GetAccessTokenAsync();
        if (string.IsNullOrEmpty(token))
        {
            return;
        }

        var headers = new Dictionary<string, string> { ["Authorization"] = $"Bearer {token}" };
        var apiBase = _baseUrl.TrimEnd('/');

        // Remove leftover user from any previous interrupted run
        await Page.APIRequest.DeleteAsync($"{apiBase}/api/users/{Uri.EscapeDataString("test_user_12@pixel.com")}",
            new APIRequestContextOptions { Headers = headers });

        foreach (var user in UserCollection.GetAllUsers())
        {
            await Page.APIRequest.PostAsync($"{apiBase}/api/users", new APIRequestContextOptions
            {
                Headers = headers,
                DataObject = new
                {
                    email = user.Email,
                    password = user.Password,
                    confirmPassword = user.Password
                }
            });
        }
    }

    private async Task CleanupTestUsersAsync()
    {
        var token = await GetAccessTokenAsync();
        if (string.IsNullOrEmpty(token))
        {
            return;
        }

        var headers = new Dictionary<string, string> { ["Authorization"] = $"Bearer {token}" };
        var apiBase = _baseUrl.TrimEnd('/');

        foreach (var user in UserCollection.GetAllUsers())
        {
            await Page.APIRequest.DeleteAsync($"{apiBase}/api/users/{Uri.EscapeDataString(user.Email)}",
                new APIRequestContextOptions { Headers = headers });
        }

        await Page.APIRequest.DeleteAsync($"{apiBase}/api/users/{Uri.EscapeDataString("test_user_12@pixel.com")}",
            new APIRequestContextOptions { Headers = headers });
    }

    /// <summary>
    /// Verify that it is possible to navigate to next page when there is more than 1 page available
    /// </summary>
    /// <returns></returns>
    [Test, Order(10)]
    public async Task Test_That_Can_NavigateToNext_When_Multiple_Pages_Are_Available()
    {
        var listUsersPage = new ListUsersPage(Page);
        await Page.RunAndWaitForResponseAsync(async () =>
        {
            await listUsersPage.GoToAsync();
        }, response =>
        {
            return response.Url.EndsWith("api/users?currentPage=1&pageSize=10") && response.Request.Method == "GET";
        });
        await Expect(listUsersPage.Rows).ToHaveCountAsync(10);
        var canNavigateToNext = await listUsersPage.CanNavigateToNext();
        Assert.That(canNavigateToNext, Is.True);
        await Page.RunAndWaitForResponseAsync(async () =>
        {
            await listUsersPage.NavigateToNextAsync();
        }, response =>
        {
            return response.Url.EndsWith("api/users?currentPage=2&pageSize=10") && response.Request.Method == "GET";
        });
        await Expect(listUsersPage.Rows).ToHaveCountAsync(2);
        await Expect(Page).ToHaveURLAsync(new Regex(".*/users/list"));
    }

    /// <summary>
    /// Verify that it is possible to navigate to previous page when current page is not first page
    /// </summary>
    /// <returns></returns>
    [Test, Order(20)]
    public async Task Test_That_Can_NavigateToPrevious_If_Not_On_First_Page()
    {
        var listUsersPage = new ListUsersPage(Page);
        await listUsersPage.GoToAsync();
        await listUsersPage.NavigateToNextAsync();
        var canNavigateToPrevious = await listUsersPage.CanNavigateToPrevious();
        Assert.That(canNavigateToPrevious, Is.True);
        await listUsersPage.NavigateToPreviousAsync();
        var usersCount = await listUsersPage.GetCountAsync();
        Assert.That(usersCount, Is.EqualTo(10));
        await Expect(Page).ToHaveURLAsync(new Regex(".*/users/list"));
    }

    /// <summary>
    /// Verify that it is possible to change page size
    /// </summary>
    /// <param name="pageSize"></param>
    /// <param name="expectedCount"></param>
    /// <returns></returns>
    [Order(30)]
    [TestCase("20", 12)]
    [TestCase("10", 10)]
    public async Task Test_That_Can_ChangePageSize(string pageSize, int expectedCount)
    {
        var listUsersPage = new ListUsersPage(Page);
        await listUsersPage.GoToAsync();
        await listUsersPage.SetPageSizeAsync(pageSize);
        var usersCount = await listUsersPage.GetCountAsync();
        Assert.That(usersCount, Is.EqualTo(expectedCount));
        await Expect(Page).ToHaveURLAsync(new Regex(".*/users/list"));
    }

    /// <summary>
    /// Verify that it is possible to search for users
    /// </summary>
    /// <param name="searchFilter"></param>
    /// <param name="pageSize"></param>
    /// <param name="expectedRowCount"></param>
    /// <returns></returns>
    [Order(40)]
    [TestCase("1", "10", 3)]
    [TestCase("2", "10", 1)]
    [TestCase("user", "20", 11)]
    [TestCase("user_1", "10", 3)]
    [TestCase("user_2", "10", 1)]
    [TestCase("user", "10", 10)]
    [TestCase("users_1", "10", 0)]
    public async Task Test_That_Can_Search_Users(string searchFilter, string pageSize, int expectedRowCount)
    {
        var listUsersPage = new ListUsersPage(Page);
        await listUsersPage.GoToAsync();
        await listUsersPage.SetPageSizeAsync(pageSize);
        await listUsersPage.SearchAsync(searchFilter);
        var count = await listUsersPage.GetCountAsync();
        Assert.That(count, Is.EqualTo(expectedRowCount));
        await Expect(Page).ToHaveURLAsync(new Regex(".*/users/list"));

    }

    /// <summary>
    /// Verify that roles can be assigned to user
    /// </summary>
    /// <param name="userName"></param>
    /// <param name="roleToAdd"></param>
    /// <returns></returns>
    [Order(50)]
    [TestCase("test_user_1@pixel.com", "IdentityAdmin")] 
    public async Task Verify_that_Can_Add_Roles_To_Users(string userName, string roleToAdd)
    {
        var listUsersPage = new ListUsersPage(Page);
        await listUsersPage.GoToAsync();
        await listUsersPage.EditAsync(userName);
        var editUserPage = new EditUserPage(Page);
        await Assert.ThatAsync(async () => await editUserPage.TryAddRole(roleToAdd), Is.True);
    }

    [Order(55)]
    [TestCase("test_user_1@pixel.com", "IdentityAdmin")]
    public async Task Verify_that_Can_Not_Add_Duplciate_Roles_To_Users(string userName, string roleToAdd)
    {
        var listUsersPage = new ListUsersPage(Page);
        await listUsersPage.GoToAsync();
        await listUsersPage.EditAsync(userName);
        await Page.Locator("button#btnAddRole").ClickAsync();
        var dialog = Page.Locator("div[role='dialog']");
        await dialog.Locator("input.mud-select-input").FillAsync(roleToAdd);
        await Page.Locator("div.mud-popover-provider div.mud-list div.mud-list-item-text").WaitForAsync(new LocatorWaitForOptions
        {            
            Timeout = 5000
        });     
        var exists = (await Page.Locator("div.mud-popover-provider div.mud-list div.mud-list-item-text").CountAsync()) == 1;
        Assert.That(exists, Is.True);
        if (exists)
        {
            await Page.Locator("div.mud-popover-provider div.mud-list div.mud-list-item-text").ClickAsync();
            await dialog.Locator("button#btnAddRole").ClickAsync();
            await Assert.ThatAsync(async () => await dialog.Locator("div#errorMessage").InnerTextAsync(), Is.EqualTo("IdentityAdmin role is already assigned to user."));
            await dialog.Locator(".mud-dialog-title button").ClickAsync();
        }
    }

    /// <summary>
    /// Verify that assigned roles can be removed from users
    /// </summary>
    /// <param name="userName"></param>
    /// <param name="roleToDelete"></param>
    /// <returns></returns>
    [Order(60)]
    [TestCase("test_user_1@pixel.com", "IdentityAdmin")]   
    public async Task Verify_that_Can_Delete_Roles_From_Users(string userName, string roleToDelete)
    {
        var listUsersPage = new ListUsersPage(Page);
        await listUsersPage.GoToAsync();
        await listUsersPage.EditAsync(userName);
        var editUserPage = new EditUserPage(Page);
        await Assert.ThatAsync(async () => await editUserPage.TryRemoveRole(roleToDelete), Is.True);
    }


    /// <summary>
    /// Verify that claims can be assigned to user
    /// </summary>
    /// <param name="userName"></param>
    /// <param name="roleToAdd"></param>
    /// <returns></returns>
    [Order(70)]
    [TestCase("test_user_3@pixel.com", "read-write", "applications", true, false)]
    [TestCase("test_user_4@pixel.com", "read-write", "roles", true, false)]   
    public async Task Verify_that_Can_Add_Claims_To_Users(string userName, string claimType, string claimValue,
            bool includeInAccessToken, bool includeInIdentityToken)
    {
        var listUsersPage = new ListUsersPage(Page);
        await listUsersPage.GoToAsync();
        await listUsersPage.EditAsync(userName);
        var editUserPage = new EditUserPage(Page);
        await Assert.ThatAsync(async () => await editUserPage.AddClaimAsync(claimType, claimValue, includeInAccessToken, includeInIdentityToken), Is.True);
    }

    /// <summary>
    /// Verify that assigned claims can be removed from users
    /// </summary>
    /// <param name="userName"></param>
    /// <param name="roleToDelete"></param>
    /// <returns></returns>
    [Order(80)]
    [TestCase("test_user_3@pixel.com", "read-write", "applications")]
    [TestCase("test_user_4@pixel.com", "read-write", "roles")]
    public async Task Verify_that_Can_Delete_Claims_From_Users(string userName, string claimType, string claimValue)
    {
        var listUsersPage = new ListUsersPage(Page);
        await listUsersPage.GoToAsync();
        await listUsersPage.EditAsync(userName);
        var editUserPage = new EditUserPage(Page);
        var deletedCount = await editUserPage.DeleteClaimsAsync(claimType, claimValue);
        Assert.That(deletedCount, Is.EqualTo(1));
    }

    /// <summary>
    /// Verify that it is possible to delete existing users
    /// </summary>
    /// <param name="roleName"></param>
    /// <returns></returns>
    [Order(120)]
    [TestCaseSource(typeof(UserCollection), nameof(UserCollection.GetAllUsers))]
    public async Task Test_That_Can_Delete_Users(User user)
    {
        var listUsersPage = new ListUsersPage(Page);
        await listUsersPage.GoToAsync();
        await listUsersPage.SetPageSizeAsync("10");
        var deleted = await listUsersPage.DeleteAsync(user.Email);
        Assert.That(deleted, Is.True);
        await listUsersPage.SearchAsync(string.Empty);
        await listUsersPage.SearchAsync(user.Email);
        await Expect(listUsersPage.Rows).ToHaveCountAsync(0);
        await Expect(Page).ToHaveURLAsync(new Regex(".*/users/list"));
    }

    /// <summary>
    /// Verify that create user form can't be submitted with incorrect data
    /// </summary>
    /// <param name="userEmail"></param>
    /// <param name="userPassword"></param>
    /// <param name="errorMessage"></param>
    /// <returns></returns>
    [Order(125)]
    [TestCase("test_user_12@pixel.com", "", "The Password field is required.")]
    [TestCase("", "tesT-useR-secreT-12", "The Email field is required.")]
    public async Task Test_That_Can_Not_Submit_Create_User_Form_With_Incorrect_Details(string userEmail, string userPassword, string errorMessage)
    {
        var listUsersPage = new ListUsersPage(Page);
        await listUsersPage.GoToAsync();
        await listUsersPage.ShowNewUserDialogAsync();
        var addUserComponent = new AddUserComponent(Page);
        await addUserComponent.FillNewUserDetails(new User(userEmail, userPassword));
        await addUserComponent.SumbitFormAsync();
        await Assert.ThatAsync(async () => await addUserComponent.HasErrorMessage(errorMessage), Is.True);
        await addUserComponent.CloseDialogAsync();
    }

    /// <summary>
    /// Verify that user account can be created
    /// </summary>
    /// <param name="userEmail"></param>
    /// <param name="userPassword"></param>
    /// <returns></returns>
    [Order(130)]
    [TestCase("test_user_12@pixel.com", "tesT-useR-secreT-12")]   
    public async Task Test_That_Can_Create_User_Account(string userEmail, string userPassword)
    {
        var listUsersPage = new ListUsersPage(Page);
        await listUsersPage.GoToAsync();
        await listUsersPage.ShowNewUserDialogAsync();
        var addUserComponent = new AddUserComponent(Page);
        await addUserComponent.FillNewUserDetails(new User(userEmail, userPassword));
        var userCreated = await addUserComponent.SubmitAndCloseNotificationAsync();
        Assert.That(userCreated, Is.True);
    }

    /// <summary>
    /// Verify that user account can't be created with a duplicate email
    /// </summary>
    /// <param name="userEmail"></param>
    /// <param name="userPassword"></param>
    /// <returns></returns>
    [Order(140)]
    [TestCase("test_user_12@pixel.com", "tesT-useR-secreT-12")]
    public async Task Test_That_Can_Not_Create_User_Account_With_Duplicate_Email(string userEmail, string userPassword)
    {
        var listUsersPage = new ListUsersPage(Page);
        await listUsersPage.GoToAsync();
        await listUsersPage.ShowNewUserDialogAsync();
        var addUserComponent = new AddUserComponent(Page);
        await addUserComponent.FillNewUserDetails(new User(userEmail, userPassword));
        var userCreated = await addUserComponent.SubmitAndCloseNotificationAsync();
        Assert.That(userCreated, Is.False);
    }
}
