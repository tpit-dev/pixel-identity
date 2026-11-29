using System.ComponentModel.DataAnnotations;

namespace Pixel.Identity.Shared.Request;

/// <summary>
/// Request to rename an existing role
/// </summary>
public record UpdateRoleNameRequest
{
    /// <summary>
    /// Id of the role to rename
    /// </summary>
    [Required]
    public required string RoleId { get; init; }

    /// <summary>
    /// New name of the role
    /// </summary>
    [Required]
    public required string NewName { get; init; }
}
