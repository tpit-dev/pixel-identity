using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Playwright;

namespace Pixel.Identity.UI.Tests.PageModels;

internal class LogoutPage
{
    private readonly IPage page;

    /// <summary>
    /// constructor
    /// </summary>
    /// <param name="page"></param>
    public LogoutPage(IPage page)
    {
        this.page = page;
    }

    /// <summary>
    /// Logout using the sign out menu item
    /// </summary>
    /// <returns></returns>
    public async Task LogoutAsync()
    {
        await page.ClickAsync("#signedInMenu");
        await page.ClickAsync("#signOutMenuItem");
        await page.ClickAsync("#confirmLogoutButton");
        await page.WaitForURLAsync(new Regex(".*/authentication/logged-out"), new PageWaitForURLOptions
        { 
            WaitUntil = WaitUntilState.NetworkIdle 
        });       
    }
}
