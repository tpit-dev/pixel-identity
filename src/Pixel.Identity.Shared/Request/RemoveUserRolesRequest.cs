using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Pixel.Identity.Shared.ViewModels;

namespace Pixel.Identity.Shared.Request;

/// <summary>
/// Request to remove roles from a user
/// </summary>
public record RemoveUserRolesRequest
{
    /// <summary>
    /// Name of the user
    /// </summary>
    [Required]
    public required string UserName { get; init; }

    /// <summary>
    /// Roles to remove
    /// </summary>
    public required List<UserRoleViewModel> RolesToRemove { get; init; }
}
