using System.Configuration;
using System.Security.Claims;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using OpenIddict.MongoDb.Models;
using Pixel.Identity.Shared;
using Pixel.Identity.Store.Mongo.Models;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Pixel.Identity.Store.Mongo;

/// <summary>
/// Worker is reponsible for setting up the initial values in database
/// </summary>
public class Worker : IHostedService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IConfiguration _configuration;
    private readonly ProviderOptions _providerOptions;
    private readonly IOptions<CorsOptions> _corsOptions;
    private readonly ILogger<Worker> _logger;

    public Worker(IServiceProvider serviceProvider, IConfiguration configuration, IOptions<CorsOptions> corsOptions, IOptions<ProviderOptions> providerOptions, ILogger<Worker> logger)
    {
        _serviceProvider = serviceProvider;
        _configuration = configuration;
        _corsOptions = corsOptions;
        _providerOptions = providerOptions.Value;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        
        var applicationManager = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();

        if (await applicationManager.FindByClientIdAsync("pixel-identity-ui") is null)
        {
            if (!string.IsNullOrEmpty(_providerOptions.IdentityHost))
            {
                await applicationManager.CreateAsync(new OpenIddictApplicationDescriptor
                {
                    ClientId = "pixel-identity-ui",
                    ConsentType = ConsentTypes.Implicit,
                    DisplayName = "Pixel Identity",
                    ClientType = ClientTypes.Public,
                    PostLogoutRedirectUris =
                    {
                        new Uri($"{_providerOptions.IdentityHost}/authentication/logout-callback")
                    },
                            RedirectUris =
                    {
                        new Uri($"{_providerOptions.IdentityHost}/authentication/login-callback")
                    },
                    Permissions =
                    {
                        Permissions.Endpoints.Authorization,
                        Permissions.Endpoints.EndSession,
                        Permissions.Endpoints.Token,
                        Permissions.Endpoints.Introspection,
                        Permissions.GrantTypes.AuthorizationCode,
                        Permissions.GrantTypes.RefreshToken,
                        Permissions.ResponseTypes.Code,
                        Permissions.Scopes.Email,
                        Permissions.Scopes.Profile,
                        Permissions.Scopes.Roles
                    },
                    Requirements =
                    {
                        Requirements.Features.ProofKeyForCodeExchange
                    }
                });
                _logger.LogInformation("Added application descriptor for pixel-identity-ui");
            }
            else
            {
                throw new ConfigurationErrorsException("A non-empty value is required for 'IdentityHost'");
            }

            var scopeManager = scope.ServiceProvider.GetRequiredService<IOpenIddictScopeManager>();
            if (await scopeManager.CountAsync() == 0)
            {
                await scopeManager.CreateAsync(new OpenIddictScopeDescriptor
                {
                    Name = "persistence-api",
                    DisplayName = "Persistence Api"
                });

                await scopeManager.CreateAsync(new OpenIddictScopeDescriptor
                {
                    Name = "offline_access",
                    DisplayName = "Offline Access"
                });
                _logger.LogInformation("Added persistence-api and offline_access scopes");
            }

            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
            if (roleManager.Roles.Count() == 0)
            {
                await roleManager.CreateAsync(new ApplicationRole { Name = "IdentityAdmin" });
                var role = await roleManager.FindByNameAsync("IdentityAdmin");
               
                await AddClaimAsync("identity_read_write", "users");
                await AddClaimAsync("identity_read_write", "roles");
                await AddClaimAsync("identity_read_write", "applications");
                await AddClaimAsync("identity_read_write", "scopes");
               
                async Task AddClaimAsync(string type, string value)
                {
                    var claim = new Claim(type, value);
                    claim.Properties.Add("IncludeInAccessToken", "true");
                    claim.Properties.Add("IncludeInIdentityToken", "true");
                    await roleManager.AddClaimAsync(role, claim);
                }
                _logger.LogInformation("Added role IdentityAdmin and required claims");
            }

            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            if (userManager.Users.Count() == 0)
            {
                if (!string.IsNullOrEmpty(_providerOptions.InitAdminUser) && !string.IsNullOrEmpty(_providerOptions.InitAdminUserPass))
                {
                    var adminUser = new ApplicationUser();
                    await userManager.SetUserNameAsync(adminUser, _providerOptions.InitAdminUser);
                    await userManager.SetEmailAsync(adminUser, _providerOptions.InitAdminUser);
                    await userManager.CreateAsync(adminUser, _providerOptions.InitAdminUserPass);
                    await userManager.ConfirmEmailAsync(adminUser, await userManager.GenerateEmailConfirmationTokenAsync(adminUser));
                    //assign IdentityAdmin role to user
                    await userManager.AddToRoleAsync(adminUser, "IdentityAdmin");
                    _logger.LogInformation("Added InitAdminUser and assigned IdentityAdmin role to it.");
                }
                else
                {
                    throw new ConfigurationErrorsException("A non - empty value is required for 'InitAdminUser' and 'InitAdminUserPass'") ;
                }
            }
        }

        //For each application, add redirect uri to allowed origin list on default cors policy
        var defaultCorsPolicy = _corsOptions.Value.GetPolicy(_corsOptions.Value.DefaultPolicyName);
        Func<IQueryable<object>, IQueryable<OpenIddictMongoDbApplication>> query = apps =>
        {
            return apps.Where(app => true).Select(s => s as OpenIddictMongoDbApplication);
        };      
        await foreach (var app in applicationManager.ListAsync(query, CancellationToken.None))
        {
            var redirectUris = await applicationManager.GetRedirectUrisAsync(app);
            foreach (var uri in redirectUris.Select(s => new Uri(s)))
            {
                var origin = $"{uri.Scheme}://{uri.Authority}";
                if (!defaultCorsPolicy.Origins.Contains(origin))
                {
                    defaultCorsPolicy.Origins.Add(origin);
                }
            }
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}



