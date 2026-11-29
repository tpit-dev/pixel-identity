using System.ComponentModel.DataAnnotations;
using Pixel.Identity.Shared.ViewModels;

namespace Pixel.Identity.Shared.Request;

/// <summary>
/// Request to remove a claim from a user or role
/// </summary>
public record RemoveClaimRequest
{
    /// <summary>
    /// User or Role from which claim should be removed
    /// </summary>
    [Required]
    public required string Owner { get; init; }

    /// <summary>
    /// Claim to remove
    /// </summary>
    public required ClaimViewModel ClaimToRemove { get; init; }
}
