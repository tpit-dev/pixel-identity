namespace Pixel.Identity.Shared;

public sealed class ProviderOptions
{
    public bool AllowUserRegistration { get; set; } = true;
    public bool AutoMigrate { get; set; }
    public string? IdentityHost { get; set; }
    public string? InitAdminUser { get; set; }
    public string? InitAdminUserPass { get; set; }
    public CertificateOptions Certificates { get; set; } = new();
}

public sealed class CertificateOptions
{
    public string? EncryptionCertificatePath { get; set; }
    public string? EncryptionCertificateKey { get; set; }
    public string? SigningCertificatePath { get; set; }
    public string? SigningCertificateKey { get; set; }
}
