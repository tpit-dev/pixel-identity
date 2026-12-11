using System.Threading.Tasks;
using Microsoft.Playwright;
using Pixel.Identity.UI.Tests.ComponentModels;

namespace Pixel.Identity.UI.Tests.PageModels.Roles;

internal class ListRolesPage : ListPage
{       
    /// <summary>
    /// constructor
    /// </summary>
    /// <param name="page"></param>
    public ListRolesPage(IPage page) : base(page, new TableComponent(page, page.Locator("#tblRoles")))
    {
     
    }

    protected override string GetRequestUrl()
    {
        return "api/roles";
    }

    protected override string GetFilterParameterName()
    {
        return "roleFilter";
    }

    /// <summary>
    /// Click on roles link to navigate to roles/list page if required   
    /// </summary>  
    /// <returns></returns>
    public async Task GoToAsync(bool forceReload = false)
    {
        if (!Page.Url.EndsWith("roles/list"))
        {
            await Page.RunAndWaitForResponseAsync(async () =>
            {
                await Page.ClickAsync("a[href='./roles/list']");
            }, response =>
            {
                return response.Url.Contains("api/roles?") && response.Request.Method == "GET";
            });
            await Table.Rows.First.WaitForAsync(new LocatorWaitForOptions
            {
                Timeout = 5000
            });
        }
        else if (forceReload)
        {
            await ReloadAsync();
        }
        else
        {
            await ResetTableStateAsync();
        }
    }
}
