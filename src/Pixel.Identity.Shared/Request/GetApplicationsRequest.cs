namespace Pixel.Identity.Shared.Request;

/// <summary>
/// Request data for retrieving applications.
/// </summary>
public class GetApplicationsRequest : PagedDataRequest
{
    public string ApplicationFilter { get; set; } = string.Empty;
}
