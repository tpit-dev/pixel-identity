using System.Threading.Tasks;
using Microsoft.Playwright;

namespace Pixel.Identity.UI.Tests.PageModels.Scopes
{
    internal class EditScopePage
    {
        private readonly IPage _page;
       
        /// <summary>
        /// constructor
        /// </summary>
        /// <param name="page"></param>
        public EditScopePage(IPage page)
        {
            _page = page;           
        }

        /// <summary>
        /// Navigate to edit scope page for a given scopeName
        /// </summary>
        /// <param name="scopeName">Scope to edit</param>
        /// <returns></returns>
        public async Task GoToAsync(string scopeName)
        {
            await _page.GotoAsync($"/scopes/edit/{scopeName}");
        }

        public async Task<bool> UpdateAsync(string newDisplayName, string newDescription)
        {
            await _page.FillAsync("#inputDisplayName", newDisplayName);
            await _page.FillAsync("#inputDescription", newDescription);
            await _page.ClickAsync("#btnUpdateScope");
          
            await _page.Locator("div.mud-snackbar").WaitForAsync(new LocatorWaitForOptions
            {
                Timeout = 5000
            });
            var successSnackbar = _page.Locator("div.mud-snackbar.mud-alert-filled-success");
            if (await successSnackbar.Locator("button").IsVisibleAsync())
            {
                await successSnackbar.Locator("button").ClickAsync();
                await successSnackbar.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = 5000 });
                return true;
            }

            var errorSnackbar = _page.Locator("div.mud-snackbar.mud-alert-filled-error");
            if (await errorSnackbar.Locator("button").IsVisibleAsync())
            {
                await errorSnackbar.Locator("button").ClickAsync();
                await errorSnackbar.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = 5000 });
                return false;
            }
            return false;
        }


        public async Task<bool> CheckIfResourceExists(string resource)
        {
            var resourceCount = await _page.Locator("div.mud-grid > div.mud-grid-item").CountAsync();
            for (var i = 0; i < resourceCount; i++)
            {
                var resourceItem = _page.Locator("div.mud-grid > div.mud-grid-item").Nth(i);
                if ((await resourceItem.TextContentAsync())?.Equals(resource) ?? false)
                {                   
                    return true;
                }
            }
            return false;
        }

        public async Task<bool> AddResourceAsync(string resource)
        {
            await _page.ClickAsync("#btnAddResources");
            await _page.FillAsync("#inputResourceName", resource);
            await _page.ClickAsync("#btnAddResource");
            await _page.ClickAsync("#btnUpdateScope");
            await _page.Locator("div.mud-snackbar").WaitForAsync(new LocatorWaitForOptions
            {
                Timeout = 5000
            });
            var successSnackbar = _page.Locator("div.mud-snackbar.mud-alert-filled-success");
            if (await successSnackbar.Locator("button").IsVisibleAsync())
            {
                await successSnackbar.Locator("button").ClickAsync();
                await successSnackbar.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = 5000 });
                return true;
            }

            var errorSnackbar = _page.Locator("div.mud-snackbar.mud-alert-filled-error");
            if (await errorSnackbar.Locator("button").IsVisibleAsync())
            {
                await errorSnackbar.Locator("button").ClickAsync();
                await errorSnackbar.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = 5000 });
                return false;
            }
            return false;
        }

        public async Task<bool> DeleteResourceAsync(string resource)
        { 
            var resourceCount =  await _page.Locator("div.mud-grid > div.mud-grid-item").CountAsync();
            for(var i=0; i<resourceCount; i++)
            {
                var resourceItem = _page.Locator("div.mud-grid > div.mud-grid-item").Nth(i);
                if((await resourceItem.TextContentAsync())?.Equals(resource) ?? false)
                {
                    await resourceItem.Locator("button").ClickAsync();
                    return true;
                }
            }
            return false;
        }

    }
}
