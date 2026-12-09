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

    /// <summary>
    /// Click on roles link to navigate to roles/list page if required   
    /// </summary>  
    /// <returns></returns>
    public async Task GoToAsync()
    {
        if (!Page.Url.EndsWith("users/list"))
        {
            await Page.RunAndWaitForRequestAsync(async () =>
            {
                await Page.ClickAsync("a[href='./users/list']");
            }, request =>
            {
                return request.Url.Contains("api/users?") && request.Method == "GET";
            });
            await Page.Locator("div#tblUsers table tbody tr").Nth(0).WaitForAsync(new LocatorWaitForOptions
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
