using System.ComponentModel.DataAnnotations;
using Pixel.Identity.Shared.ViewModels;

namespace Pixel.Identity.Shared.Request;

/// <summary>
/// Request to modify an existing claim on a user or role
/// </summary>
public record UpdateClaimRequest
{
    /// <summary>
    /// User or Role on which claim should be updated
    /// </summary>
    [Required]
    public required string Owner { get; init; }

    /// <summary>
    /// Existing claim to be replaced
    /// </summary>
    public required ClaimViewModel Original { get; init; }

    /// <summary>
    /// New claim details
    /// </summary>
    public required ClaimViewModel Modified { get; init; }
}
