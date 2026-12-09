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

    /// <summary>
    /// Click on roles link to navigate to roles/list page if required   
    /// </summary>  
    /// <returns></returns>
    public async Task GoToAsync()
    {
        if (!Page.Url.EndsWith("applications/list"))
        {
            await Page.RunAndWaitForRequestAsync(async () =>
            {
                await Page.ClickAsync("a[href='./applications/list']");
            }, request =>
            {
                return request.Url.Contains("api/applications?") && request.Method == "GET";
            });
        }
        else
        {
            await ResetTableStateAsync();
        }
    }
}