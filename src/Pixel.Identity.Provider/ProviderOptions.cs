using System.Collections.Generic;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Pixel.Identity.Shared;

namespace Pixel.Identity.Provider;

public sealed class ProviderOptionsValidator : IValidateOptions<ProviderOptions>
{
    private readonly bool _isProduction;

    public ProviderOptionsValidator(bool isProduction)
    {
        _isProduction = isProduction;
    }

    public ValidateOptionsResult Validate(string name, ProviderOptions options)
    {
        if (!_isProduction)
        {
            return ValidateOptionsResult.Success;
        }

        var failures = new List<string>();
        if (options.IdentityHost.IsEmpty())
        {
            failures.Add("Provider:IdentityHost is required in production.");
        }

        if (options.Certificates.EncryptionCertificatePath.IsEmpty() ||
            options.Certificates.EncryptionCertificateKey.IsEmpty())
        {
            failures.Add("Provider:Certificates:EncryptionCertificatePath and EncryptionCertificateKey are required in production.");
        }

        if (options.Certificates.SigningCertificatePath.IsEmpty() ||
            options.Certificates.SigningCertificateKey.IsEmpty())
        {
            failures.Add("Provider:Certificates:SigningCertificatePath and SigningCertificateKey are required in production.");
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}

public static class ProviderOptionsServiceCollectionExtensions
{
    public static IServiceCollection AddProviderOptions(
        this IServiceCollection services,
        IConfiguration configuration,
        bool isProduction)
    {
        services.AddSingleton<IValidateOptions<ProviderOptions>>(_ =>
            new ProviderOptionsValidator(isProduction));

        services.AddOptions<ProviderOptions>()
            .BindConfiguration("Provider")
            .ValidateOnStart();

        return services;
    }
}
