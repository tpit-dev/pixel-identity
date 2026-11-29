namespace Pixel.Identity.Shared.Request;

/// <summary>
/// Base class for a paged data request
/// </summary>
public class PagedDataRequest
{
    protected readonly int MaxPageSize = 50;

    private int _currentPage = 1;
    /// <summary>
    /// Current page for the request
    /// </summary>
    public int CurrentPage
    {
        get => _currentPage;
        set
        {
            if (value >= 1)
            {
                _currentPage = value;
            }
        }
    }

    private int _pageSize = 10;
    /// <summary>
    /// Page size for the request
    /// </summary>
    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = (value > MaxPageSize) ? MaxPageSize : value;
    }

    /// <summary>
    /// Number of items to skip
    /// </summary>
    public int Skip => (CurrentPage - 1) * PageSize;

    /// <summary>
    /// Number of items to take
    /// </summary>
    public int Take => PageSize;
}
