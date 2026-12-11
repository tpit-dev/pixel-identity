using System.Threading.Tasks;
using Microsoft.Playwright;
using Pixel.Identity.UI.Tests.ComponentModels;

namespace Pixel.Identity.UI.Tests.PageModels.Applications;

internal class ListApplicationsPage : ListPage
{
    /// <summary>
    /// constructor
    /// </summary>
    /// <param name="page"></param>
    public ListApplicationsPage(IPage page) : base(page, new TableComponent(page, page.Locator("#tblApplications")))
    {

    }

    protected override string GetRequestUrl()
    {
        return "api/applications";
    }

    protected override string GetFilterParameterName()
    {
        return "applicationFilter";
    }

    /// <summary>
    /// Click on roles link to navigate to roles/list page if required   
    /// </summary>  
    /// <returns></returns>
    public async Task GoToAsync()
    {
        if (!Page.Url.EndsWith("applications/list"))
        {
            await Page.RunAndWaitForResponseAsync(async () =>
            {
                await Page.ClickAsync("a[href='./applications/list']");
            }, response =>
            {
                return response.Url.Contains("api/applications?") && response.Request.Method == "GET";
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
}