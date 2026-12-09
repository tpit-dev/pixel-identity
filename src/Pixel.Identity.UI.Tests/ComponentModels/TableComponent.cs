using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Playwright;

namespace Pixel.Identity.UI.Tests.ComponentModels;
/// <summary>
/// Automation wrapper around MudTable component
/// </summary>
internal class TableComponent
{
    protected readonly IPage Page;
    protected readonly ILocator Table;   
   
    /// <summary>
    /// constructor
    /// </summary>
    /// <param name="page"></param>
    /// <param name="table"></param>
    public TableComponent(IPage page, ILocator table)
    {
        Page = page;
        Table = table;        
    }

    /// <summary>
    /// Apply filter without waiting for any request to finish.
    /// This is useful where filter are executed locally.
    /// </summary>
    /// <param name="filter">Filter text to apply</param>
    /// <returns></returns>
    public async Task SearchAsync(string filter)
    {
        await Table.Locator("#txtSearchBox").FillAsync(filter);
        await Table.Locator("#txtSearchBox").PressAsync("Enter");
    }

    /// <summary>
    /// Search roles matching specified filter and wait for requet to finish
    /// </summary>
    /// <param name="filter">search text</param>
    /// <param name="requestUrl">Used with RequestFinished predicate</param>
    /// <returns></returns>
    public async Task SearchAndWaitForRequestAsync(string filter, string requestUrl)
    {
        await Page.RunAndWaitForRequestFinishedAsync(async () =>
        {
           await SearchAsync(filter);
        },
        new PageRunAndWaitForRequestFinishedOptions
        {
           Predicate = request =>
           {
               return request.Url.Contains($"{requestUrl}?") && request.Method == "GET";
           }
        });
    }

    /// <summary>
    /// Clear any active search filter and return to page 1 without leaving the list page
    /// </summary>
    public async Task ResetStateAsync(string requestUrl)
    {
        var searchBox = Table.Locator("#txtSearchBox");
        if (!string.IsNullOrEmpty(await searchBox.InputValueAsync()))
        {
            await SearchAndWaitForRequestAsync(string.Empty, requestUrl);
        }

        if (await CanNavigateToPrevious())
        {
            await Page.RunAndWaitForRequestFinishedAsync(async () =>
            {
                await Table.Locator("div.mud-table-pagination div.mud-table-pagination-actions>button").Nth(0).ClickAsync();
            },
            new PageRunAndWaitForRequestFinishedOptions
            {
                Predicate = request => request.Url.Contains($"{requestUrl}?") && request.Method == "GET"
            });
        }
    }

    /// <summary>
    /// Locator for data rows in the table body
    /// </summary>
    public ILocator Rows => Table.Locator("table.mud-table-root>tbody tr");

    /// <summary>
    /// Get the number of roles avaialbe on roles table
    /// </summary>
    /// <returns></returns>
    public async Task<int> GetRowCountAsync()
    {
        return await Rows.CountAsync();
    }

    /// <summary>
    /// Get all the matching rows filterd by predicate
    /// </summary>
    /// <param name="predicate">Predicate to filter rows</param>
    /// <returns></returns>
    public async Task<IEnumerable<ILocator>> GetMatchingRowsAsync(Func<ILocator, Task<bool>> predicate)
    {
        var matchingRows = new List<ILocator>();
        var rowCount = await GetRowCountAsync();
        for (var i = 0; i < rowCount; i++)
        {
            var row = Table.Locator("table.mud-table-root>tbody tr").Nth(i);
            if (await predicate(row))
            {
                matchingRows.Add(row);  
            }
        }
        return matchingRows;
    }

    /// <summary>
    /// Search for specified role and click the edit button and wait for request to finish
    /// </summary>
    /// <param name="predicate">Predicate to select target row</param>
    /// <param name="requestUrl">Used with RequestFinished predicate</param>
    /// <returns></returns>
    public async Task<bool> EditFirstMatchingRowAsync(Func<ILocator, Task<bool>> predicate, string requestUrl)
    {
        var rowCount = await GetRowCountAsync();
        for (var i = 0; i < rowCount; i++)
        {
            var row = Table.Locator("table.mud-table-root>tbody tr").Nth(i);
            if (await predicate(row))
            {
                await Page.RunAndWaitForRequestFinishedAsync(async () =>
                {
                    await row.Locator("#btnEdit").ClickAsync();
                },
                new PageRunAndWaitForRequestFinishedOptions
                {
                    Predicate = request => request.Url.Contains($"{requestUrl}") && request.Method == "GET"
                });                        
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Search for specifed role and click on delete button
    /// </summary>
    /// <param name="predicate">Predicate to select target row</param>
    /// <param name="requestUrl">Used with RequestFinished predicate</param>
    /// <returns></returns>
    public async Task<bool> DeleteFirstMatchingRowAsync(Func<ILocator, Task<bool>> predicate, string requestUrl)
    {
        var rowCount = await GetRowCountAsync();
        for (var i = 0; i < rowCount; i++)
        {
            var row = Table.Locator("table.mud-table-root>tbody tr").Nth(i);          
            if (await predicate(row))
            {
                await row.Locator("#btnDelete").ClickAsync();
                await Page.Locator("div[role='dialog'] button.mud-button-text-primary").ClickAsync();
                // Wait for the app's success message instead of the request event, which timed out even though the delete was processed
                var snackbar = Page.Locator("div.mud-snackbar.mud-alert-filled-success");
                await snackbar.WaitForAsync();
                await snackbar.Locator("button").ClickAsync();
                await snackbar.WaitForAsync(new LocatorWaitForOptions
                {
                    State = WaitForSelectorState.Detached,
                    Timeout = 5000
                });
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Change page size on table and wait for get request to finish.
    /// </summary>
    /// <param name="pageSize">Page size to be set</param>
    /// <param name="requestUrl">Used with RequestFinished predicate</param>
    /// <returns></returns>
    public async Task<bool> SetPageSizeAndWaitForRequestAsync(string pageSize, string requestUrl)
    {
        if ((await Table.Locator("div.mud-table-pagination-select").InnerTextAsync()).Equals(pageSize))
        {
            return true;
        }
        await Table.Locator("div.mud-table-pagination div.mud-select[id*='select']").ClickAsync();
        //popup node is not within table
        var itemsCount = await Page.Locator("div.mud-popover-provider div.mud-list-item-text>p").CountAsync();
        for (var i = 0; i < itemsCount; i++)
        {
            var item = Page.Locator("div.mud-popover-provider div.mud-list-item-text>p").Nth(i);
            var itemText = await item.TextContentAsync();
            if (itemText?.Equals(pageSize) ?? false)
            {
                await Page.RunAndWaitForRequestFinishedAsync(async () =>
                {
                    await item.ClickAsync();
                },
                new PageRunAndWaitForRequestFinishedOptions
                {
                    Predicate = request => request.Url.Contains($"{requestUrl}?") && request.Method == "GET"
                });
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Check if it is possible to navigate to next page
    /// </summary>
    /// <returns></returns>
    public async Task<bool> CanNavigateToNext()
    {
        return await Table.Locator("div.mud-table-pagination div.mud-table-pagination-actions>button").Nth(2).IsEnabledAsync();
    }

    /// <summary>
    /// Navigate to next page and wait for request to finish
    /// </summary>
    /// <param name="requestUrl">Used with RequestFinished predicate</param>
    /// <returns></returns>
    public async Task<bool> NavigateToNextAndWaitForRequestAsync(string requestUrl)
    {
        if (await CanNavigateToNext())
        {
            await Page.RunAndWaitForRequestFinishedAsync(async () =>
            {
                await Table.Locator("div.mud-table-pagination div.mud-table-pagination-actions>button").Nth(2).ClickAsync();
            },
            new PageRunAndWaitForRequestFinishedOptions
            {
                Predicate = request => request.Url.Contains($"{requestUrl}?") && request.Method == "GET"
            });
            return true;
        }
        return false;
    }

    /// <summary>
    /// Check if it is possible to navigate to previous page
    /// </summary>
    /// <returns></returns>
    public async Task<bool> CanNavigateToPrevious()
    {
        return await Table.Locator("div.mud-table-pagination div.mud-table-pagination-actions>button").Nth(1).IsEnabledAsync();

    }

    /// <summary>
    /// Navigate to previous page and wait for request to finish
    /// </summary>
    /// <param name="requestUrl">Used with RequestFinished predicate</param>
    /// <returns></returns>
    public async Task<bool> NavigateToPreviousAndWaitForRequestAsync(string requestUrl)
    {
        if (await CanNavigateToPrevious())
        {
            await Page.RunAndWaitForRequestFinishedAsync(async () =>
            {
                await Table.Locator("div.mud-table-pagination div.mud-table-pagination-actions>button").Nth(1).ClickAsync();
            },
            new PageRunAndWaitForRequestFinishedOptions
            {
                Predicate = request => request.Url.Contains($"{requestUrl}?") && request.Method == "GET"
            });
            return true;
        }
        return false;
    }
}
