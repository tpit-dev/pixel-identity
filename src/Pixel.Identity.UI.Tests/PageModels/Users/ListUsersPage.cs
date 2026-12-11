using System.Threading.Tasks;
using Microsoft.Playwright;
using Pixel.Identity.UI.Tests.ComponentModels;

namespace Pixel.Identity.UI.Tests.PageModels.Users;

internal class ListUsersPage : ListPage
{
    /// <summary>
    /// constructor
    /// </summary>
    /// <param name="page"></param>
    /// <param name="table"></param>
    public ListUsersPage(IPage page) : base(page, new TableComponent(page, page.Locator("#tblUsers")))
    {
    }

    protected override string GetRequestUrl()
    {
        return "api/users";
    }

    protected override string GetFilterParameterName()
    {
        return "UsersFilter";
    }

    /// <summary>
    /// Click on roles link to navigate to roles/list page if required   
    /// </summary>  
    /// <returns></returns>
    public async Task GoToAsync()
    {
        if (!Page.Url.EndsWith("users/list"))
        {
            await Page.RunAndWaitForResponseAsync(async () =>
            {
                await Page.ClickAsync("a[href='./users/list']");
            }, response =>
            {
                return response.Url.Contains("api/users?") && response.Request.Method == "GET";
            });
            await Table.Rows.First.WaitForAsync(new LocatorWaitForOptions
            {
                Timeout = 5000
            });
        }
        else
        {
            await ResetTableStateAsync();
        }
    }

    /// <summary>
    /// Click the + button to show create user dialog
    /// </summary>
    /// <returns></returns>
    public async Task ShowNewUserDialogAsync()
    {
        await Page.ClickAsync("#btnNew");
        await Page.Locator("div[role='dialog']").WaitForAsync(new LocatorWaitForOptions
        {
            Timeout = 5000
        });       
    }
}
