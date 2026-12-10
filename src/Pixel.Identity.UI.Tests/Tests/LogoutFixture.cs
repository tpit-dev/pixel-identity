using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using NUnit.Framework;
using Pixel.Identity.UI.Tests.Helpers;
using Pixel.Identity.UI.Tests.NUnit;
using Pixel.Identity.UI.Tests.PageModels;

namespace Pixel.Identity.UI.Tests;

[TestFixture, Order(20)]
internal class LogoutFixture : PageIsolationTest
{
    private IConfiguration _configuration;
    private string _baseUrl;
  
    /// <summary>
    /// constructor
    /// </summary>
    public LogoutFixture()
    {
        _configuration = ConfigurationFactory.Create();
        _baseUrl = _configuration["BaseUrl"];
    }

    /// <summary>
    /// Validate that it should be possible to sign out
    /// </summary>
    /// <returns></returns>
    //[Ignore("Logout doesn't properly navigate to authentication/logged-out but gets stuck at authentication/logout-callback on docker builds")]
    [Test, Order(1)]
    public async Task Validate_That_Can_Sign_Out()
    {
        var loginPage = new LoginPage(Page);      
        await loginPage.GoToAsync(_baseUrl);
        await loginPage.LoginAsync(_configuration["UserEmail"], _configuration["UserSecret"], false);
        var logoutPage = new LogoutPage(Page);
        await logoutPage.LogoutAsync();
        await Expect(Page.Locator("#loginPageLink")).ToBeVisibleAsync(new() { Timeout = 15_000 });
    }

}
