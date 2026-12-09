using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Playwright;

namespace Pixel.Identity.UI.Tests.PageModels;

internal class LogoutPage
{
    private readonly IPage _page;

    /// <summary>
    /// constructor
    /// </summary>
    /// <param name="page"></param>
    public LogoutPage(IPage page)
    {
        _page = page;
    }

    /// <summary>
    /// Logout using the sign out menu item
    /// </summary>
    /// <returns></returns>
    public async Task LogoutAsync()
    {
        await _page.ClickAsync("#signedInMenu");
        await _page.ClickAsync("#signOutMenuItem");
        await _page.ClickAsync("#confirmLogoutButton");
        await Assertions.Expect(_page).ToHaveURLAsync(new Regex(".*/authentication/logged-out"), new PageAssertionsToHaveURLOptions
        {
            Timeout = 15000
        });       
    }
}
