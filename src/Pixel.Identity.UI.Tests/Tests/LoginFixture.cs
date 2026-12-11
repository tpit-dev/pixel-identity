using System.Threading.Tasks;
using NUnit.Framework;
using Pixel.Identity.UI.Tests.Helpers;
using Pixel.Identity.UI.Tests.NUnit;
using Pixel.Identity.UI.Tests.PageModels;

namespace Pixel.Identity.UI.Tests;


[TestFixture, Order(30)]
internal class LoginFixture : PageIsolationTest
{
    private static readonly User LoginTestUser = new("login_acct@pixel.com", "tesT-logiN-secreT-1");
    private readonly string _baseUrl;

    /// <summary>
    /// constructor
    /// </summary>
    public LoginFixture()
    {
        _baseUrl = ConfigurationFactory.Create()["BaseUrl"];
    }

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        var api = await CreateAdminApiContextAsync();
        try
        {
            await TestDataManager.DeleteUsersAsync(api, _baseUrl, [LoginTestUser.Email]);
            await TestDataManager.SeedUsersAsync(api, _baseUrl, [LoginTestUser]);
        }
        finally
        {
            await api.DisposeAsync();
        }
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        var api = await CreateAdminApiContextAsync();
        try
        {
            await TestDataManager.DeleteUsersAsync(api, _baseUrl, [LoginTestUser.Email]);
        }
        finally
        {
            await api.DisposeAsync();
        }
    }

    /// <summary>
    /// Validate that email and password fields are required for sign in 
    /// </summary>
    /// <returns></returns>
    [Test, Order(1)]
    public async Task Validate_That_UserEmail_And_Credentials_Are_Required()
    {
        var loginPage = new LoginPage(Page);
        await loginPage.GoToAsync(_baseUrl);
        await loginPage.LoginAsync(string.Empty, string.Empty, false);
        await Expect(Page.Locator("#Input_Email-error")).ToHaveTextAsync("The Email field is required.");
        await Expect(Page.Locator("#Input_Password-error")).ToHaveTextAsync("The Password field is required.");
    }

    /// <summary>
    /// Validate that user can not login with incorrect credentials
    /// </summary>
    /// <returns></returns>
    [Test, Order(2)]
    public async Task Validate_That_User_Can_Not_LogIn_With_Incorrect_Credentials()
    {
        var loginPage = new LoginPage(Page);
        await loginPage.GoToAsync(_baseUrl);
        await loginPage.LoginAsync(LoginTestUser.Email, "unknown-secret", false);
        await Expect(Page.Locator("#account>div.text-danger")).ToHaveTextAsync("Invalid login attempt.");
    }

    /// <summary>
    /// validate taht user can login with correct email and password combination
    /// </summary>
    /// <returns></returns>
    [Test, Order(3)]
    public async Task Validate_That_User_Can_LogIn_With_Correct_Credentials()
    {        
        var loginPage = new LoginPage(Page);      
        await loginPage.GoToAsync(_baseUrl);
        await loginPage.LoginAsync(LoginTestUser.Email, LoginTestUser.Password, false);       
        await Expect(Page.Locator("#signedInMenu")).ToBeVisibleAsync(new() { Timeout = 15_000 });
    }
}
