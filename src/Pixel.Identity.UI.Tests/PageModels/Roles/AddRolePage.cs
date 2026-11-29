using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Playwright;

namespace Pixel.Identity.UI.Tests.PageModels.Roles;

internal class AddRolePage
{
    private readonly IPage _page;

    /// <summary>
    /// constructor
    /// </summary>
    /// <param name="page"></param>
    public AddRolePage(IPage page)
    {
        _page = page;
    }

    /// <summary>
    /// Click on roles link to navigate to roles/list page if required
    /// and click the new role button on roles/list page
    /// </summary> 
    /// <returns></returns>
    public async Task GoToAsync()
    {
        if (!_page.Url.EndsWith("roles/list"))
        {
            await _page.RunAndWaitForRequestAsync(async () =>
            {
                await _page.ClickAsync("a[href='./roles/list']");
            }, request =>
            {
                return request.Url.EndsWith("api/roles") && request.Method == "GET";
            });
        }
        await _page.ClickAsync("#btnNew");
    }

    /// <summary>
    /// Add a new role and wait for navigation to roles/list page.
    /// Close the success snack alert shown after creating the role succesfully.
    /// </summary>
    /// <param name="roleName">Name of the role to create</param>
    /// <returns></returns>
    public async Task CreateRole(string roleName)
    {
        await _page.FillAsync("#inputRoleName", roleName);
        await _page.ClickAsync("#btnCreate");
        await _page.WaitForURLAsync(new Regex(".*/roles/list"), new PageWaitForURLOptions
        {
            WaitUntil = WaitUntilState.NetworkIdle
        });
        //wait for the snackbar to show up
        await _page.Locator("div.mud-snackbar").WaitForAsync(new LocatorWaitForOptions
        {
            Timeout = 5000
        });
        await _page.Locator("div.mud-snackbar.mud-alert-filled-success button").ClickAsync();
        await _page.WaitForSelectorAsync("div.mud-snackbar.mud-alert-filled-success", new PageWaitForSelectorOptions
        {
            State = WaitForSelectorState.Detached,
            Timeout = 5000
        });
    }
}
