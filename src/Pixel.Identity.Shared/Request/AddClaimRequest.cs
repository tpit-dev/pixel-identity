using System.ComponentModel.DataAnnotations;
using Pixel.Identity.Shared.ViewModels;

namespace Pixel.Identity.Shared.Request;

/// <summary>
/// Request to add a claim to a user or role
/// </summary>
public record AddClaimRequest
{
    /// <summary>
    /// User or Role to which claim should be added
    /// </summary>
    [Required]
    public required string Owner { get; init; }

    /// <summary>
    /// Claim to add
    /// </summary>
    public required ClaimViewModel ClaimToAdd { get; init; }
}
