namespace Pixel.Identity.Shared.Models;

/// <summary>
/// Represents login information and source for a user record.
/// </summary>
public record UserLoginInfo
{
    public required string LoginProvider { get; init; }

    public required string ProviderKey { get; init; }

    public required string ProviderDisplayName { get; init; }
}
