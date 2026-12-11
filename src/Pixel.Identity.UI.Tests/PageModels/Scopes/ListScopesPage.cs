using System.Threading.Tasks;
using Microsoft.Playwright;
using Pixel.Identity.UI.Tests.ComponentModels;

namespace Pixel.Identity.UI.Tests.PageModels.Scopes
{
    internal class ListScopesPage : ListPage
    {        
        /// <summary>
        /// constructor
        /// </summary>
        /// <param name="page"></param>
        public ListScopesPage(IPage page) :base(page, new TableComponent(page, page.Locator("#tblScopes")))
        {
           
        }

        protected override string GetRequestUrl()
        {
            return "api/scopes";
        }

        protected override string GetFilterParameterName()
        {
            return "scopesFilter";
        }

        /// <summary>
        /// Click on roles link to navigate to roles/list page if required   
        /// </summary>  
        /// <returns></returns>
        public async Task GoToAsync(bool forceReload = false)
        {
            if (!Page.Url.EndsWith("scopes/list"))
            {
                await Page.RunAndWaitForResponseAsync(async () =>
                {
                    await Page.ClickAsync("a[href='./scopes/list']");
                }, response =>
                {
                    return response.Url.Contains("api/scopes?") && response.Request.Method == "GET";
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
}
