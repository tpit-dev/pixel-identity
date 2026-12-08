using System;
using System.Collections.Generic;
using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Pixel.Identity.Shared;

namespace Pixel.Identity.Provider;

public sealed class ProviderOptionsValidator : IValidateOptions<ProviderOptions>
{
    private readonly IHostEnvironment _environment;

    public ProviderOptionsValidator(IHostEnvironment environment)
    {
        _environment = environment;
    }

    public ValidateOptionsResult Validate(string name, ProviderOptions options)
    {
        var failures = new List<string>();

        if (options.ForwardedHeaders.ForwardLimit is <= 0)
        {
            failures.Add("Provider:ForwardedHeaders:ForwardLimit must be greater than zero when specified.");
        }

        foreach (var proxy in options.ForwardedHeaders.KnownProxies)
        {
            if (string.IsNullOrWhiteSpace(proxy) || !IPAddress.TryParse(proxy, out _))
            {
                failures.Add($"Provider:ForwardedHeaders:KnownProxies contains an invalid IP address '{proxy}'.");
            }
        }

        foreach (var network in options.ForwardedHeaders.KnownNetworks)
        {
            if (string.IsNullOrWhiteSpace(network) || !IPNetwork.TryParse(network, out _))
            {
                failures.Add($"Provider:ForwardedHeaders:KnownNetworks contains an invalid CIDR network '{network}'.");
            }
        }

        if (!_environment.IsDevelopment())
        {
            if (options.IdentityHost.IsEmpty() || !Uri.TryCreate(options.IdentityHost, UriKind.Absolute, out _))
            {
                failures.Add("Provider:IdentityHost must be a valid absolute URI in non-development environments.");
            }

            if (options.Certificates.EncryptionCertificatePath.IsEmpty() ||
                options.Certificates.EncryptionCertificateKey.IsEmpty())
            {
                failures.Add("Provider:Certificates:EncryptionCertificatePath and EncryptionCertificateKey are required in non-development environments.");
            }

            if (options.Certificates.SigningCertificatePath.IsEmpty() ||
                options.Certificates.SigningCertificateKey.IsEmpty())
            {
                failures.Add("Provider:Certificates:SigningCertificatePath and SigningCertificateKey are required in non-development environments.");
            }
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}

public static class ProviderOptionsServiceCollectionExtensions
{
    public static ProviderOptions AddProviderOptions(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var section = configuration.GetSection("Provider");

        services.AddSingleton<IValidateOptions<ProviderOptions>, ProviderOptionsValidator>();
        services.AddOptions<ProviderOptions>()
            .Bind(section)
            .ValidateOnStart();

        var providerOptions = section.Get<ProviderOptions>() ?? new ProviderOptions();
        var validation = new ProviderOptionsValidator(environment)
            .Validate(Options.DefaultName, providerOptions);
        if (validation.Failed)
        {
            throw new OptionsValidationException(
                Options.DefaultName,
                typeof(ProviderOptions),
                validation.Failures);
        }

        return providerOptions;
    }
}
