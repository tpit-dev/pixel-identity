using System.Security.Cryptography;
using System.Text.Json;
using Mapster;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Abstractions;
using OpenIddict.EntityFrameworkCore.Models;
using Pixel.Identity.Shared.ViewModels;

namespace Pixel.Identity.Store.Sql.Shared;

/// <summary>
/// Mapster configuration for mapping between the EF Core / ASP.NET Identity models and Pixel Identity view models
/// </summary>
public static class MapsterProfile
{
    public static void Configure(TypeAdapterConfig config)
    {
        // OpenIddict changed OpenIddictApplicationDescriptor.Type to ClientType and marked the original
        // Type property as Obsolete with IsError = True. Mapster maps by matching source members, and
        // ApplicationViewModel has no Type member, so the obsolete property is never touched.
        Func<ApplicationViewModel, JsonWebKeySet> jsonWebKeySetMapper = a =>
        {
            if (!string.IsNullOrEmpty(a.JsonWebKeySet))
            {
                var jsonWebKey = JsonWebKeyConverter.ConvertFromECDsaSecurityKey(GetEcDsaSigningKey(a.JsonWebKeySet));
                return new JsonWebKeySet
                {
                    Keys = { jsonWebKey }
                };
            }
            return null;
        };

        config.NewConfig<ApplicationViewModel, OpenIddictApplicationDescriptor>()
            .Map(d => d.JsonWebKeySet, s => jsonWebKeySetMapper(s));

        Func<OpenIddictEntityFrameworkCoreApplication, Dictionary<string, string>> settingsMapper = application =>
        {
            if (string.IsNullOrEmpty(application.Settings))
                return new();
            
            var settingsDictionary = JsonSerializer.Deserialize<Dictionary<string, string>>(application.Settings);
            return settingsDictionary;
        };

        config.NewConfig<OpenIddictEntityFrameworkCoreApplication, ApplicationViewModel>()
            .Map(d => d.Id, s => s.Id.ToString())
            .Ignore(d => d.IsConfidentialClient)
            .Ignore(d => d.JsonWebKeySet)
            .Ignore(d => d.ClientSecret)
            .Map(d => d.RedirectUris, s => ParseUris(s.RedirectUris))
            .Map(d => d.PostLogoutRedirectUris, s => ParseUris(s.PostLogoutRedirectUris))
            .Map(d => d.Permissions, s => ParseList(s.Permissions))
            .Map(d => d.Requirements, s => ParseList(s.Requirements))
            .Map(d => d.Settings, s => settingsMapper(s));

        config.NewConfig<IdentityUser<Guid>, UserDetailsViewModel>()
            .Map(d => d.Id, s => s.Id.ToString())
            .Ignore(d => d.UserRoles)
            .Ignore(d => d.UserClaims);

        config.NewConfig<IdentityRole<Guid>, UserRoleViewModel>()
            .Map(d => d.RoleId, s => s.Id.ToString())
            .Map(d => d.RoleName, s => s.Name)
            .Ignore(d => d.Claims);

        config.NewConfig<ScopeViewModel, OpenIddictScopeDescriptor>()
            .Ignore(d => d.DisplayNames)
            .Ignore(d => d.Properties)
            .Ignore(d => d.Descriptions);

        config.NewConfig<OpenIddictEntityFrameworkCoreScope, ScopeViewModel>()
            .Map(d => d.Id, s => s.Id.ToString())
            .Map(d => d.Resources, s => ParseList(s.Resources));
    }

    // OpenIddict stores list values as a bracketed, comma-separated string, e.g. ["a","b"].
    // A null or empty value (for example a scope with no resources) maps to an empty list.
    static List<string> ParseList(string value)
    {
        var trimmed = value?.Trim(']', '[');
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return [];
        }

        return trimmed.Split(',')
            .Select(p => p.Trim('\"'))
            .Where(p => p.Length > 0)
            .ToList();
    }

    static List<Uri> ParseUris(string value) =>
        ParseList(value)
            .Select(u => new Uri(u, UriKind.RelativeOrAbsolute))
            .ToList();

    static ECDsaSecurityKey GetEcDsaSigningKey(ReadOnlySpan<char> key)
    {
        var algorithm = ECDsa.Create();
        algorithm.ImportFromPem(key);
        
        return new ECDsaSecurityKey(algorithm);
    }
}
