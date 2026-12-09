using System;
using System.Threading.Tasks;
using Microsoft.Playwright;
using Pixel.Identity.UI.Tests.ComponentModels;

namespace Pixel.Identity.UI.Tests.PageModels.Scopes
{
    internal class EditScopePage
    {
        private readonly IPage _page;
        private readonly DialogComponent _dialogComponent;
       
        /// <summary>
        /// constructor
        /// </summary>
        /// <param name="page"></param>
        public EditScopePage(IPage page)
        {
            _page = page;
            _dialogComponent = new DialogComponent(page);
        }

        /// <summary>
        /// Navigate to edit scope page for a given scopeId
        /// </summary>
        /// <param name="baseUrl">Base URL of the identity application</param>
        /// <param name="scopeId">Id of the scope to edit</param>
        /// <returns></returns>
        public async Task GoToAsync(string baseUrl, string scopeId)
        {
            await _page.GotoAsync($"{baseUrl.TrimEnd('/')}/scopes/edit/{Uri.EscapeDataString(scopeId)}");
        }

        public async Task<bool> UpdateAsync(string newDisplayName, string newDescription)
        {
            await _page.FillAsync("#inputDisplayName", newDisplayName);
            await _page.FillAsync("#inputDescription", newDescription);
            await _page.ClickAsync("#btnUpdateScope");
            return await _dialogComponent.EnsureSuccessAsync();
        }


        public async Task<bool> CheckIfResourceExists(string resource)
        {
            await _page.Locator("#btnUpdateScope").WaitForAsync(new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Visible,
                Timeout = 5000
            });
            var resourceItems = _page.Locator("div.mud-grid > div.mud-grid-item");
            var resourceCount = await resourceItems.CountAsync();
            for (var i = 0; i < resourceCount; i++)
            {
                var resourceItem = resourceItems.Nth(i);
                if ((await resourceItem.TextContentAsync())?.Trim().Equals(resource) ?? false)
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
            return await _dialogComponent.EnsureSuccessAsync();
        }

        public async Task<bool> DeleteResourceAsync(string resource)
        {
            await _page.Locator("#btnUpdateScope").WaitForAsync(new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Visible,
                Timeout = 5000
            });
            var resourceItems = _page.Locator("div.mud-grid > div.mud-grid-item");
            var resourceCount = await resourceItems.CountAsync();
            for (var i = 0; i < resourceCount; i++)
            {
                var resourceItem = resourceItems.Nth(i);
                if ((await resourceItem.TextContentAsync())?.Trim().Equals(resource) ?? false)
                {
                    await resourceItem.Locator("button").ClickAsync();
                    await _page.ClickAsync("#btnUpdateScope");
                    return await _dialogComponent.EnsureSuccessAsync();
                }
            }
            return false;
        }

    }
}
