using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Web;
using Microsoft.Playwright;

namespace Pixel.Identity.UI.Tests.ComponentModels;
/// <summary>
/// Automation wrapper around MudTable component
/// </summary>
internal class TableComponent
{
    protected readonly IPage Page;
    protected readonly ILocator Table;
    private readonly DialogComponent _dialogComponent;

    /// <summary>
    /// constructor
    /// </summary>
    /// <param name="page"></param>
    /// <param name="table"></param>
    public TableComponent(IPage page, ILocator table)
    {
        Page = page;
        Table = table;
        _dialogComponent = new DialogComponent(page);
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
    /// Search rows matching specified filter and wait for response to finish
    /// </summary>
    /// <param name="filter">search text</param>
    /// <param name="requestUrl">Used with response URL predicate</param>
    /// <param name="filterParamName">Query parameter name carrying the search filter</param>
    /// <returns></returns>
    public async Task SearchAndWaitForRequestAsync(string filter, string requestUrl, string filterParamName = null)
    {
        var expectedFilter = filter ?? string.Empty;
        await Page.RunAndWaitForResponseAsync(async () =>
        {
            await SearchAsync(expectedFilter);
        }, response => MatchesTableQuery(
            response,
            requestUrl,
            filterParamName: filterParamName,
            expectedFilter: expectedFilter,
            expectedCurrentPage: 1));
        await WaitForTableLoadedAsync();
    }

    /// <summary>
    /// Clear any active search filter, reset page size to default (10), and return to page 1 without leaving the list page
    /// </summary>
    public async Task ResetStateAsync(string requestUrl, string filterParamName = null, string defaultPageSize = "10")
    {
        var searchBox = Table.Locator("#txtSearchBox");
        if (!string.IsNullOrEmpty(await searchBox.InputValueAsync()))
        {
            await SearchAndWaitForRequestAsync(string.Empty, requestUrl, filterParamName);
        }

        await SetPageSizeAndWaitForRequestAsync(defaultPageSize, requestUrl);

        if (await CanNavigateToPrevious())
        {
            await Page.RunAndWaitForResponseAsync(async () =>
            {
                await Table.Locator("div.mud-table-pagination div.mud-table-pagination-actions>button").Nth(0).ClickAsync();
            }, response => MatchesTableQuery(response, requestUrl, expectedCurrentPage: 1));
            await WaitForTableLoadedAsync();
        }
    }

    /// <summary>
    /// Locator for data rows in the table body
    /// </summary>
    public ILocator Rows => Table.Locator("table.mud-table-root>tbody tr");

    /// <summary>
    /// Locator for the Next page pagination button
    /// </summary>
    public ILocator NextPageButton => Table.Locator("div.mud-table-pagination div.mud-table-pagination-actions>button").Nth(2);

    /// <summary>
    /// Locator for the Previous page pagination button
    /// </summary>
    public ILocator PreviousPageButton => Table.Locator("div.mud-table-pagination div.mud-table-pagination-actions>button").Nth(1);

    /// <summary>
    /// Get the number of rows available in the table
    /// </summary>
    /// <returns></returns>
    public async Task<int> GetRowCountAsync()
    {
        return await Rows.CountAsync();
    }

    /// <summary>
    /// Get all the matching rows filtered by predicate
    /// </summary>
    /// <param name="predicate">Predicate to filter rows</param>
    /// <returns></returns>
    public async Task<IEnumerable<ILocator>> GetMatchingRowsAsync(Func<ILocator, Task<bool>> predicate)
    {
        var matchingRows = new List<ILocator>();
        var rowCount = await GetRowCountAsync();
        for (var i = 0; i < rowCount; i++)
        {
            var row = Rows.Nth(i);
            if (await predicate(row))
            {
                matchingRows.Add(row);
            }
        }
        return matchingRows;
    }

    /// <summary>
    /// Click the edit button on the first matching row and wait for response to finish
    /// </summary>
    /// <param name="predicate">Predicate to select target row</param>
    /// <param name="requestUrl">Used with response URL predicate</param>
    /// <returns></returns>
    public async Task<bool> EditFirstMatchingRowAsync(Func<ILocator, Task<bool>> predicate, string requestUrl)
    {
        var rowCount = await GetRowCountAsync();
        for (var i = 0; i < rowCount; i++)
        {
            var row = Rows.Nth(i);
            if (await predicate(row))
            {
                await Page.RunAndWaitForResponseAsync(async () =>
                {
                    await row.Locator("#btnEdit").ClickAsync();
                }, response => response.Url.Contains($"{requestUrl}") && response.Request.Method == "GET");
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Click the delete button on the first matching row and confirm deletion
    /// </summary>
    /// <param name="predicate">Predicate to select target row</param>
    /// <param name="requestUrl">Unused; retained for signature compatibility</param>
    /// <returns></returns>
    public async Task<bool> DeleteFirstMatchingRowAsync(Func<ILocator, Task<bool>> predicate, string requestUrl)
    {
        var rowCount = await GetRowCountAsync();
        for (var i = 0; i < rowCount; i++)
        {
            var row = Rows.Nth(i);
            if (await predicate(row))
            {
                await row.Locator("#btnDelete").ClickAsync();
                await Page.Locator("div[role='dialog'] button.mud-button-text-primary").ClickAsync();
                await _dialogComponent.ExpectSuccessAsync();
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Change page size on table and wait for get response to finish.
    /// </summary>
    /// <param name="pageSize">Page size to be set</param>
    /// <param name="requestUrl">Used with response URL predicate</param>
    /// <returns></returns>
    public async Task<bool> SetPageSizeAndWaitForRequestAsync(string pageSize, string requestUrl)
    {
        if ((await Table.Locator("div.mud-table-pagination-select").InnerTextAsync()).Trim().Equals(pageSize))
        {
            return true;
        }
        await Table.Locator("div.mud-table-pagination div.mud-select[id*='select']").ClickAsync();
        //popup node is not within table
        var items = Page.Locator("div.mud-popover-provider div.mud-list-item-text>p");
        await items.First.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 5000
        });
        var itemsCount = await items.CountAsync();
        for (var i = 0; i < itemsCount; i++)
        {
            var item = items.Nth(i);
            var itemText = await item.TextContentAsync();
            if (itemText?.Trim().Equals(pageSize) ?? false)
            {
                await Page.RunAndWaitForResponseAsync(async () =>
                {
                    await item.ClickAsync();
                }, response => MatchesTableQuery(response, requestUrl, expectedPageSize: pageSize));
                await WaitForTableLoadedAsync();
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
        return await NextPageButton.IsEnabledAsync();
    }

    /// <summary>
    /// Navigate to next page and wait for response to finish
    /// </summary>
    /// <param name="requestUrl">Used with response URL predicate</param>
    /// <returns></returns>
    public async Task<bool> NavigateToNextAndWaitForRequestAsync(string requestUrl)
    {
        if (await CanNavigateToNext())
        {
            await Page.RunAndWaitForResponseAsync(async () =>
            {
                await NextPageButton.ClickAsync();
            }, response => MatchesTableQuery(response, requestUrl, minCurrentPage: 2));
            await WaitForTableLoadedAsync();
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
        return await PreviousPageButton.IsEnabledAsync();
    }

    /// <summary>
    /// Navigate to previous page and wait for response to finish
    /// </summary>
    /// <param name="requestUrl">Used with response URL predicate</param>
    /// <returns></returns>
    public async Task<bool> NavigateToPreviousAndWaitForRequestAsync(string requestUrl)
    {
        if (await CanNavigateToPrevious())
        {
            await Page.RunAndWaitForResponseAsync(async () =>
            {
                await PreviousPageButton.ClickAsync();
            }, response => MatchesTableQuery(response, requestUrl, minCurrentPage: 1));
            await WaitForTableLoadedAsync();
            return true;
        }
        return false;
    }

    private async Task WaitForTableLoadedAsync()
    {
        await Table.Locator(".mud-table-loading").WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Hidden,
            Timeout = 5000
        });
    }

    private static bool MatchesTableQuery(
        IResponse response,
        string requestUrl,
        string filterParamName = null,
        string expectedFilter = null,
        string expectedPageSize = null,
        int? expectedCurrentPage = null,
        int? minCurrentPage = null)
    {
        if (response.Request.Method != "GET" ||
            !response.Url.Contains($"{requestUrl}?", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var query = HttpUtility.ParseQueryString(new Uri(response.Url).Query);

        if (expectedCurrentPage.HasValue &&
            !string.Equals(query["currentPage"], expectedCurrentPage.Value.ToString(), StringComparison.Ordinal))
        {
            return false;
        }

        if (minCurrentPage.HasValue &&
            (!int.TryParse(query["currentPage"], out var actualPage) || actualPage < minCurrentPage.Value))
        {
            return false;
        }

        if (expectedPageSize is not null &&
            !string.Equals(query["pageSize"], expectedPageSize, StringComparison.Ordinal))
        {
            return false;
        }

        if (filterParamName is not null && expectedFilter is not null)
        {
            var actualFilter = query[filterParamName] ?? string.Empty;
            if (!string.Equals(actualFilter, expectedFilter, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }
}
