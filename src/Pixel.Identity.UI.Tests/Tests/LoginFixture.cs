using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using NUnit.Framework;
using Pixel.Identity.UI.Tests.Helpers;
using Pixel.Identity.UI.Tests.NUnit;
using Pixel.Identity.UI.Tests.PageModels;

namespace Pixel.Identity.UI.Tests;


[TestFixture, Order(30)]
internal class LoginFixture : PageIsolationTest
{
    private IConfiguration _configuration;
    private string _baseUrl;

    /// <summary>
    /// constructor
    /// </summary>
    public LoginFixture()
    {
        _configuration = ConfigurationFactory.Create();
        _baseUrl = _configuration["BaseUrl"];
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
        await loginPage.LoginAsync(_configuration["UserEmail"], "unknown-secret", false);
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
        await loginPage.LoginAsync(_configuration["UserEmail"], _configuration["UserSecret"], false);       
        await Expect(Page.Locator("#signedInMenu")).ToBeVisibleAsync(new() { Timeout = 15_000 });
    }
}
