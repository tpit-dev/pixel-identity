namespace Pixel.Identity.Shared.Request;

/// <summary>
/// Request data for retrieving scopes.
/// </summary>
public class GetScopesRequest : PagedDataRequest
{
    public string ScopesFilter { get; set; } = string.Empty;
}
