namespace Pixel.Identity.Shared.Request;

/// <summary>
/// Request data for retrieving roles.
/// </summary>
public class GetRolesRequest : PagedDataRequest
{
    /// <summary>
    /// Retrieve only those roles that start with RoleFilter
    /// </summary>
    public string RoleFilter { get; set; } = string.Empty;
}
