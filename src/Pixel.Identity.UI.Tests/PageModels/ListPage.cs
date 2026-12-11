using System;
using System.Threading.Tasks;
using Microsoft.Playwright;
using Pixel.Identity.UI.Tests.ComponentModels;

namespace Pixel.Identity.UI.Tests.PageModels
{
  
    internal abstract class ListPage
    {
        protected readonly IPage Page;
        protected readonly TableComponent Table;
        
        /// <summary>
        /// constructor
        /// </summary>
        /// <param name="page"></param>
        public ListPage(IPage page, TableComponent table)
        {
            Page = page;
            Table = table;
        }

        protected abstract string GetRequestUrl();

        protected virtual string GetFilterParameterName() => null;

        protected Task ResetTableStateAsync() => Table.ResetStateAsync(GetRequestUrl(), GetFilterParameterName());

        protected async Task ReloadAsync()
        {
            var requestUrl = GetRequestUrl();
            await Page.RunAndWaitForResponseAsync(async () =>
            {
                await Page.ReloadAsync();
            }, response => response.Url.Contains($"{requestUrl}?") && response.Request.Method == "GET");
            await Table.Rows.First.WaitForAsync(new LocatorWaitForOptions
            {
                Timeout = 5000
            });
        }
       
        /// <summary>
        /// Click on add new button on list page to navigate to add new page
        /// </summary>
        /// <returns></returns>
        public async Task AddNew()
        {
            await Page.ClickAsync("#btnNew");
        }

        /// <summary>
        /// Search rows matching specified filter
        /// </summary>
        /// <param name="filter">search text</param>
        /// <returns></returns>
        public async Task SearchAsync(string filter)
        {
            await Table.SearchAndWaitForRequestAsync(filter, GetRequestUrl(), GetFilterParameterName());
        }

        /// <summary>
        /// Locator for rows in the table
        /// </summary>
        public ILocator Rows => Table.Rows;

        /// <summary>
        /// Locator for the Next page pagination button
        /// </summary>
        public ILocator NextPageButton => Table.NextPageButton;

        /// <summary>
        /// Locator for the Previous page pagination button
        /// </summary>
        public ILocator PreviousPageButton => Table.PreviousPageButton;

        /// <summary>
        /// Get the number of rows available in table
        /// </summary>
        /// <returns></returns>
        public async Task<int> GetCountAsync()
        {
            return await Table.GetRowCountAsync();
        }

        /// <summary>
        /// Search for specified key and click edit button on first matching row
        /// </summary>
        /// <param name="key"></param>
        /// <returns></returns>
        public async Task<bool> EditAsync(string key)
        {
            await SearchAsync(key);
            if (!await WaitForRowWithKeyAsync(key))
            {
                return false;
            }
            return await Table.EditFirstMatchingRowAsync(
                async row => (await row.Locator("td[data-label='#']").TextContentAsync())?.Trim().Equals(key) ?? false,
                GetRequestUrl());
        }

        /// <summary>
        /// Search for specified key and click delete button on first matching row
        /// </summary>
        /// <param name="key"></param>
        /// <returns></returns>
        public async Task<bool> DeleteAsync(string key)
        {
            await SearchAsync(key);
            if (!await WaitForRowWithKeyAsync(key))
            {
                return false;
            }
            return await Table.DeleteFirstMatchingRowAsync(
                async row => (await row.Locator("td[data-label='#']").TextContentAsync())?.Trim().Equals(key) ?? false,
                GetRequestUrl());
        }

        private async Task<bool> WaitForRowWithKeyAsync(string key)
        {
            try
            {
                await Table.Rows.Locator("td[data-label='#']")
                    .GetByText(key, new LocatorGetByTextOptions { Exact = true })
                    .First
                    .WaitForAsync(new LocatorWaitForOptions
                    {
                        State = WaitForSelectorState.Visible,
                        Timeout = 5000
                    });
                return true;
            }
            catch (TimeoutException)
            {
                return false;
            }
        }

        /// <summary>
        /// Set page size on table
        /// </summary>
        /// <param name="pageSize">PageSize e.g. 10, 20</param>
        /// <returns></returns>
        public async Task<bool> SetPageSizeAsync(string pageSize)
        {
            return await Table.SetPageSizeAndWaitForRequestAsync(pageSize, GetRequestUrl());
        }

        /// <summary>
        /// Check if it possible to navigate to next page
        /// </summary>
        /// <returns></returns>
        public async Task<bool> CanNavigateToNext()
        {
            return await Table.CanNavigateToNext();
        }

        /// <summary>
        /// Navigate to next page
        /// </summary>
        /// <returns></returns>
        public async Task<bool> NavigateToNextAsync()
        {
            return await Table.NavigateToNextAndWaitForRequestAsync(GetRequestUrl());
        }

        /// <summary>
        /// Check if it is possible to navigate to previous page
        /// </summary>
        /// <returns></returns>
        public async Task<bool> CanNavigateToPrevious()
        {
            return await Table.CanNavigateToPrevious();
        }

        /// <summary>
        /// Navigate to previous page
        /// </summary>
        /// <returns></returns>
        public async Task<bool> NavigateToPreviousAsync()
        {
            return await Table.NavigateToPreviousAndWaitForRequestAsync(GetRequestUrl());
        }
    }
}
