using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Playwright;

namespace Pixel.Identity.UI.Tests.PageModels.Scopes
{
    internal class AddScopePage
    {
        private readonly IPage _page;

        /// <summary>
        /// constructor
        /// </summary>
        /// <param name="page"></param>
        public AddScopePage(IPage page)
        {
            _page = page;
        }

        /// <summary>
        /// Click on scopes link to navigate to scopes/list page if required
        /// and click the new scope button on scopes/list page
        /// </summary> 
        /// <returns></returns>
        public async Task GoToAsync()
        {
            if (!_page.Url.EndsWith("scopes/list"))
            {
                await _page.RunAndWaitForRequestAsync(async () =>
                {
                    await _page.ClickAsync("a[href='./scopes/list']");
                }, request =>
                {
                    return request.Url.EndsWith("api/scopes") && request.Method == "GET";
                });
            }
            await _page.ClickAsync("#btnNew");
        }

        /// <summary>
        /// Add a new scope and wait for navigation to scopes/list page.
        /// Close the success snack alert shown after creating the scope succesfully.
        /// </summary>
        /// <param name="scopeName"></param>
        /// <param name="description"></param>
        /// <param name="resources"></param>
        /// <returns></returns>
        public async Task CreateScope(string scopeName, string description, params string[] resources)
        {
            await _page.FillAsync("#inputScopeName", scopeName);
            await _page.FillAsync("#inputDisplayName", scopeName);
            await _page.FillAsync("#inputDescription", description);
            foreach (var resource in resources)
            {
                await _page.ClickAsync("#btnAddResources");
                await _page.FillAsync("#inputResourceName", resource);
                await _page.ClickAsync("#btnAddResource");
            }
            await _page.ClickAsync("#btnAddScope");

            await _page.WaitForURLAsync(new Regex(".*/scopes/list"), new PageWaitForURLOptions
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
}
