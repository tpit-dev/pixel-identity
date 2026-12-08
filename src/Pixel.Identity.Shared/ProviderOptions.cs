namespace Pixel.Identity.Shared;

public sealed class ProviderOptions
{
    public bool AllowUserRegistration { get; set; } = true;
    public bool AutoMigrate { get; set; }
    public bool AllowPasswordFlow { get; set; }
    public bool DisableScopeValidation { get; set; }
    public bool DisableTransportSecurityRequirement { get; set; }
    public bool DisableAccessTokenEncryption { get; set; } = true;
    public string? IdentityHost { get; set; }
    public string? InitAdminUser { get; set; }
    public string? InitAdminUserPass { get; set; }
    public CertificateOptions Certificates { get; set; } = new();
    public ForwardedHeadersSettings ForwardedHeaders { get; set; } = new();
}

public sealed class ForwardedHeadersSettings
{
    public int? ForwardLimit { get; set; } = 1;
    public string[] KnownProxies { get; set; } = [];
    public string[] KnownNetworks { get; set; } = [];
}

public sealed class CertificateOptions
{
    public string? EncryptionCertificatePath { get; set; }
    public string? EncryptionCertificateKey { get; set; }
    public string? SigningCertificatePath { get; set; }
    public string? SigningCertificateKey { get; set; }
}
