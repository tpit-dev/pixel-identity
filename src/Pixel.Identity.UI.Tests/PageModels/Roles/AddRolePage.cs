using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Playwright;
using Pixel.Identity.UI.Tests.ComponentModels;

namespace Pixel.Identity.UI.Tests.PageModels.Roles;

internal class AddRolePage
{
    private readonly IPage _page;
    private readonly DialogComponent _dialogComponent;

    /// <summary>
    /// constructor
    /// </summary>
    /// <param name="page"></param>
    public AddRolePage(IPage page)
    {
        _page = page;
        _dialogComponent = new DialogComponent(page);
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
            await _page.RunAndWaitForResponseAsync(async () =>
            {
                await _page.ClickAsync("a[href='./roles/list']");
            }, response =>
            {
                return response.Url.Contains("api/roles?") && response.Request.Method == "GET";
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
        await Assertions.Expect(_page).ToHaveURLAsync(new Regex(".*/roles/list"), new PageAssertionsToHaveURLOptions
        {
            Timeout = 15000
        });
        await _dialogComponent.ExpectSuccessAsync();
    }
}
