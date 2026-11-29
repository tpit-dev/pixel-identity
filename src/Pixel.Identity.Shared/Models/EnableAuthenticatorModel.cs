namespace Pixel.Identity.Shared.Models;

/// <summary>
/// Holds the key and uri required for setting up user authenticator
/// </summary>
public record EnableAuthenticatorModel
{
    /// <summary>
    /// Formatted Key for the user authenticator
    /// </summary>
    public required string SharedKey { get; init; }

    /// <summary>
    /// QR code Uri
    /// </summary>
    public required string AuthenticatorUri { get; init; }
}
