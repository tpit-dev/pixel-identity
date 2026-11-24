using Mapster;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Abstractions;
using OpenIddict.MongoDb.Models;
using Pixel.Identity.Shared.ViewModels;
using Pixel.Identity.Store.Mongo.Models;
using System.Security.Cryptography;

namespace Pixel.Identity.Store.Mongo;

/// <summary>
/// Mapster configuration for mapping between the MongoDb models and Pixel Identity view models
/// </summary>
public static class MapsterProfile
{
    public static void Configure(TypeAdapterConfig config)
    {
        // OpenIddict changed OpenIddictApplicationDescriptor.Type to ClientType and marked the original
        // Type property as Obsolete with IsError = True. Mapster maps by matching source members, and
        // ApplicationViewModel has no Type member, so the obsolete property is never touched.

        Func<ApplicationViewModel, JsonWebKeySet?> jsonWebKeySetMapper = (a) =>
        {
            if (!string.IsNullOrEmpty(a.JsonWebKeySet))
            {
                var jsonWebKey = JsonWebKeyConverter.ConvertFromECDsaSecurityKey(GetECDsaSigningKey(a.JsonWebKeySet));
                return new JsonWebKeySet()
                {
                    Keys = { jsonWebKey }
                };
            }
            return default;
        };

        config.NewConfig<ApplicationViewModel, OpenIddictApplicationDescriptor>()
            .Map(d => d.JsonWebKeySet, s => jsonWebKeySetMapper(s));

        config.NewConfig<OpenIddictMongoDbApplication, ApplicationViewModel>()
            .Map(d => d.Id, s => s.Id.ToString())
            .Ignore(d => d.IsConfidentialClient)
            .Ignore(d => d.JsonWebKeySet)
            .Ignore(d => d.ClientSecret);

        config.NewConfig<ApplicationUser, UserDetailsViewModel>()
            .Map(d => d.Id, s => s.Id.ToString())
            .Ignore(d => d.UserRoles)
            .Ignore(d => d.UserClaims);

        config.NewConfig<ApplicationRole, UserRoleViewModel>()
            .Map(d => d.RoleId, s => s.Id.ToString())
            .Map(d => d.RoleName, s => s.Name)
            .Ignore(d => d.Claims);

        config.NewConfig<ScopeViewModel, OpenIddictScopeDescriptor>()
            .Ignore(d => d.DisplayNames)
            .Ignore(d => d.Properties)
            .Ignore(d => d.Descriptions);

        config.NewConfig<OpenIddictMongoDbScope, ScopeViewModel>()
            .Map(d => d.Id, s => s.Id.ToString());
    }

    static ECDsaSecurityKey GetECDsaSigningKey(ReadOnlySpan<char> key)
    {
        var algorithm = ECDsa.Create();
        algorithm.ImportFromPem(key);
        return new ECDsaSecurityKey(algorithm);
    }
}
