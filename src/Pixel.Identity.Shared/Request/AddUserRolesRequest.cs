using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Pixel.Identity.Shared.ViewModels;

namespace Pixel.Identity.Shared.Request;

/// <summary>
/// Request to assign roles to a user
/// </summary>
public record AddUserRolesRequest
{
    /// <summary>
    /// Name of the user
    /// </summary>
    [Required]
    public required string UserName { get; init; }

    /// <summary>
    /// Roles to assign
    /// </summary>
    public required List<UserRoleViewModel> RolesToAdd { get; init; }
}
