using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.HostFiltering;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using MudBlazor;
using MudBlazor.Services;
using OpenIddict.Abstractions;
using Pixel.Identity.Core;
using Pixel.Identity.Core.Plugins;
using Pixel.Identity.Provider.Extensions;
using Pixel.Identity.Shared;
using Quartz;
using Serilog;

namespace Pixel.Identity.Provider
{
    public class Startup
    {
        public Startup(IConfiguration configuration, IWebHostEnvironment environment)
        {
            Configuration = configuration;
            _environment = environment;
            _fileProvider = environment.ContentRootFileProvider;
        }

        public IConfiguration Configuration { get; }
        private readonly IWebHostEnvironment _environment;
        private readonly IFileProvider _fileProvider;

        /// <summary>
        /// This method gets called by the runtime. Use this method to add services to the container.
        /// For more information on how to configure your application, visit https://go.microsoft.com/fwlink/?LinkID=398940
        /// </summary>
        /// <param name="services"></param>
        public void ConfigureServices(IServiceCollection services)
        {
            //services.ConfigureHttpLogging(Configuration);

            var providerOptions = services.AddProviderOptions(Configuration, _environment);

            var pluginsOptions = new PluginOptions();
            Configuration.GetSection(PluginOptions.Plugins).Bind(pluginsOptions);

            //To forward the scheme from trusted proxies in non-IIS scenarios
            ConfigureForwardedHeaders(services, providerOptions);

            //Add plugin assembly type to application part so that controllers in this assembly can be discovered by asp.net
            services.AddControllersWithViews();
            services.AddRazorPages(options =>
            {               
                //Allow unauthorized users to access registration page when allow user registration setting is true so that users can
                //register for a new account on their own.
                if (providerOptions.AllowUserRegistration)
                {
                    options.Conventions.AllowAnonymousToAreaPage("Identity", "/Account/Register");
                }
                else
                {
                    options.Conventions.AuthorizeAreaPage("Identity", "/Account/Register", Policies.CanManageUsers);
                }
            });
            if (_environment.IsDevelopment())
            {
                services.AddSwaggerGen();
            }
           
            services.AddMudServices(config =>
            {
                config.SnackbarConfiguration.PositionClass = Defaults.Classes.Position.TopRight;
                config.SnackbarConfiguration.PreventDuplicates = false;
                config.SnackbarConfiguration.NewestOnTop = false;
                config.SnackbarConfiguration.ShowCloseIcon = true;
                config.SnackbarConfiguration.VisibleStateDuration = 10000;
                config.SnackbarConfiguration.HideTransitionDuration = 500;
                config.SnackbarConfiguration.ShowTransitionDuration = 500;
            });

            ConfigureCors(services);

            services.AddPlugin<IServicePlugin>(GetRequiredPlugin(pluginsOptions, "EmailSender"), (p, s) =>
            {
                p.ConfigureService(s, Configuration);
            });

            var authenticationBuilder = services.AddAuthentication();
            foreach (var externalProvider in pluginsOptions["OAuthProvider"])
            {
                services.AddPlugin<IExternalAuthProvider>(externalProvider, (p, s) =>
                {
                    p.AddProvider(Configuration, authenticationBuilder);
                });
            }

            services.AddPlugin<IDataStoreConfigurator>(GetRequiredPlugin(pluginsOptions, "DbStore"), (p, s) =>
            {
                p.ConfigureAutoMap(s);
                ConfigureOpenIddict(s, p, providerOptions);
                p.AddServices(s);
            });

            ConfigureAuthorizationPolicy(services);
            ConfigureQuartz(services);
        }

        /// <summary>
        /// This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        /// </summary>
        /// <param name="app"></param>
        /// <param name="env"></param>
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env, IOptions<ProviderOptions> providerOptions)
        {
            app.UseForwardedHeaders();
            app.Use(async (context, next) =>
            {
                if (context.Request.Path == "/" ||
                    context.Request.Path.Equals("/index.html", StringComparison.OrdinalIgnoreCase))
                {
                    context.Response.Redirect("/pauth/");
                    return;
                }

                await next();
            });
            app.UsePathBase("/pauth");

            if (env.IsDevelopment())
            {
                app.UseExceptionHandler("/error-local-development");
                app.UseSwagger();
                app.UseSwaggerUI(options =>
                {
                    options.SwaggerEndpoint("v1/swagger.json", "Pixel Identity");
                    options.RoutePrefix = "swagger";
                });
            }
            else
            {
                app.UseExceptionHandler("/error");
                app.UseHsts();
            }
           
            app.UseSerilogRequestLogging();

            if (!providerOptions.Value.DisableTransportSecurityRequirement)
            {
                app.UseHttpsRedirection();
            }
            app.UseBlazorFrameworkFiles();
            app.UseStaticFiles();
         
            app.UseWhen(
                context => !context.Request.Path.StartsWithSegments("/api"),
                branch => branch.UseStatusCodePagesWithReExecute("/error"));

            app.UseRouting();
            app.UseCors();

            app.UseAuthentication();
            app.UseAuthorization();
            app.UseAntiforgery();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapRazorPages();
                endpoints.MapControllers();
                endpoints.MapFallbackToFile("index.html");
            });
        }      

        /// <summary>
        /// Configure forwarded headers and host filtering so proxy headers are only accepted from trusted proxies/networks.
        /// </summary>
        private void ConfigureForwardedHeaders(IServiceCollection services, ProviderOptions providerOptions)
        {
            var forwardedSettings = providerOptions.ForwardedHeaders;
            var configuredHosts = Configuration["AllowedHosts"]?
                .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                ?? Array.Empty<string>();
            var hasExplicitAllowedHosts = configuredHosts.Length > 0 && !configuredHosts.Contains("*");

            services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor
                    | ForwardedHeaders.XForwardedProto
                    | ForwardedHeaders.XForwardedHost;
                options.ForwardLimit = forwardedSettings.ForwardLimit;

                foreach (var proxy in forwardedSettings.KnownProxies)
                {
                    options.KnownProxies.Add(IPAddress.Parse(proxy));
                }

                foreach (var network in forwardedSettings.KnownNetworks)
                {
                    options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
                }

                if (hasExplicitAllowedHosts)
                {
                    foreach (var host in configuredHosts)
                    {
                        options.AllowedHosts.Add(host);
                    }
                }
                else if (!_environment.IsDevelopment() &&
                         Uri.TryCreate(providerOptions.IdentityHost, UriKind.Absolute, out var identityUri))
                {
                    options.AllowedHosts.Add(identityUri.Host);
                }
            });

            if (!_environment.IsDevelopment() && !hasExplicitAllowedHosts &&
                Uri.TryCreate(providerOptions.IdentityHost, UriKind.Absolute, out var fallbackIdentityUri))
            {
                services.Configure<HostFilteringOptions>(options =>
                {
                    options.AllowedHosts = new[] { fallbackIdentityUri.Host };
                });
            }
        }

        /// <summary>
        /// Configure the Cors so that different clients can consume api
        /// </summary>
        /// <param name="services"></param>
        private void ConfigureCors(IServiceCollection services)
        {
            services.AddCors(options =>
            {
                options.AddDefaultPolicy(
                    builder =>
                    {
                        var allowedOrigins = Configuration["AllowedOrigins"]?
                            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                            ?? Array.Empty<string>();

                        if (allowedOrigins.Contains("*"))
                        {
                            throw new InvalidOperationException(
                                "AllowedOrigins cannot contain '*' when AllowCredentials is enabled.");
                        }

                        if (allowedOrigins.Length > 0)
                        {
                            builder.WithOrigins(allowedOrigins);
                        }

                        //This is required for pre-flight request for CORS
                        builder.AllowAnyHeader();
                        builder.AllowAnyMethod();
                        builder.AllowCredentials();
                    });
            });
        }

        /// <summary>
        /// Configure the authorization policioes used by Pixel Identity for access control
        /// </summary>
        /// <param name="services"></param>
        private void ConfigureAuthorizationPolicy(IServiceCollection services)
        {
            services.AddAuthorization(options =>
            {
                options.AddPolicy(Policies.CanManageApplications, policy =>
                {
                    policy.RequireAuthenticatedUser();
                    policy.RequireClaim(Claims.ReadWriteClaim, "applications");
                });
                options.AddPolicy(Policies.CanManageScopes, policy =>
                {
                    policy.RequireAuthenticatedUser();
                    policy.RequireClaim(Claims.ReadWriteClaim, "scopes");
                });
                options.AddPolicy(Policies.CanManageUsers, policy =>
                {
                    policy.RequireAuthenticatedUser();
                    policy.RequireClaim(Claims.ReadWriteClaim, "users");
                });
                options.AddPolicy(Policies.CanManageRoles, policy =>
                {
                    policy.RequireAuthenticatedUser();
                    policy.RequireClaim(Claims.ReadWriteClaim, "roles");
                });
            });
        }

        /// <summary>
        /// Configure core setup for OpenIddict and delegate database configuration to DbStore plugin
        /// </summary>
        /// <param name="services"></param>
        /// <param name="configurator"></param>
        private void ConfigureOpenIddict(IServiceCollection services, IDataStoreConfigurator configurator, ProviderOptions providerOptions)
        {
            //Configure Identity will call services.AddIdentity which will AddAuthentication  
            configurator.ConfigureIdentity(Configuration, services) 
            .AddSignInManager()
            .AddDefaultTokenProviders();

            services.ConfigureApplicationCookie(opts =>
            {
                opts.LoginPath = "/Identity/Account/Login";
                opts.AccessDeniedPath = "/Identity/Account/AccessDenied";
            });           

            var openIdBuilder = services.AddOpenIddict()        
            // Register the OpenIddict server components.
            .AddServer(options =>
            {
                // Enable the authorization, logout, token and userinfo endpoints.
                options.SetAuthorizationEndpointUris("connect/authorize")
                .SetEndSessionEndpointUris("connect/logout")
                .SetTokenEndpointUris("connect/token")
                .SetUserInfoEndpointUris("connect/userinfo")
                .SetIntrospectionEndpointUris("connect/introspect")
                .SetDeviceAuthorizationEndpointUris("connect/device")
                .SetEndUserVerificationEndpointUris("connect/verify");

                // When integration with third-party APIs/resource servers is desired
                if (providerOptions.DisableAccessTokenEncryption)
                {
                    options.DisableAccessTokenEncryption();
                }

                if (providerOptions.DisableScopeValidation)
                {
                    options.DisableScopeValidation();
                }

                options.RegisterScopes(
                    OpenIddictConstants.Scopes.Email,
                    OpenIddictConstants.Scopes.Profile,
                    OpenIddictConstants.Scopes.Roles,
                    OpenIddictConstants.Scopes.Phone,
                    OpenIddictConstants.Scopes.OfflineAccess);

                options.AllowAuthorizationCodeFlow()
                    .AllowDeviceAuthorizationFlow()
                    .AllowRefreshTokenFlow()
                    .AllowClientCredentialsFlow();

                if (providerOptions.AllowPasswordFlow)
                {
                    options.AllowPasswordFlow();
                }

                //https://documentation.openiddict.com/configuration/encryption-and-signing-credentials.html
                //OpenIdDict uses two types of credentials to secure the token it issues.
                //1.Encryption credentials are used to ensure the content of tokens cannot be read by malicious parties
                if (!string.IsNullOrEmpty(providerOptions.Certificates.EncryptionCertificatePath))
                {
                    var encryptionKey = LoadCertificate(
                        providerOptions.Certificates.EncryptionCertificatePath,
                        providerOptions.Certificates.EncryptionCertificateKey);
                    options.AddEncryptionCertificate(encryptionKey);
                }
                else
                {
                    options.AddDevelopmentEncryptionCertificate();
                }

                //2.Signing credentials are used to protect against tampering
                if (!string.IsNullOrEmpty(providerOptions.Certificates.SigningCertificatePath))
                {

                    var signingKey = LoadCertificate(
                        providerOptions.Certificates.SigningCertificatePath,
                        providerOptions.Certificates.SigningCertificateKey);
                    options.AddSigningCertificate(signingKey);
                }
                else
                {
                    options.AddDevelopmentSigningCertificate();
                }

                // Register the ASP.NET Core host and configure the ASP.NET Core-specific options.
                var aspNetCoreBuilder = options.UseAspNetCore()
                    .EnableAuthorizationEndpointPassthrough()
                    .EnableEndSessionEndpointPassthrough()
                    .EnableTokenEndpointPassthrough()
                    .EnableUserInfoEndpointPassthrough()
                    .EnableEndUserVerificationEndpointPassthrough()
                    .EnableStatusCodePagesIntegration();

                if (providerOptions.DisableTransportSecurityRequirement)
                {
                    aspNetCoreBuilder.DisableTransportSecurityRequirement();
                }
            })
            // Register the OpenIddict validation components.
            .AddValidation(options =>
            {
                // Import the configuration from the local OpenIddict server instance.
                options.UseLocalServer();

                // Register the ASP.NET Core host.
                options.UseAspNetCore();
            });
            configurator.ConfigureOpenIdDictStore(Configuration, openIdBuilder);
        }

        /// <summary>
        /// Configure Quartz which is a scheduler. OpenIddict uses this for cleanup of database periodically
        /// to remove outdated tokens, etc.
        /// </summary>
        /// <param name="services"></param>
        private void ConfigureQuartz(IServiceCollection services)
        {
            services.AddQuartz(options =>
            {
                options.UseSimpleTypeLoader();
                options.UseInMemoryStore();
            });

            // Register the Quartz.NET service and configure it to block shutdown until jobs are complete.
            services.AddQuartzHostedService(options => options.WaitForJobsToComplete = true);
        }

        private static Plugin GetRequiredPlugin(PluginOptions pluginsOptions, string pluginType)
        {
            var matches = pluginsOptions[pluginType].ToArray();
            if (matches.Length != 1)
            {
                throw new InvalidOperationException(
                    $"Expected exactly one '{pluginType}' plugin configured under '{PluginOptions.Plugins}', but found {matches.Length}.");
            }

            return matches[0];
        }

        private X509Certificate2 LoadCertificate(string path, string password)
        {
            if (path.IsEmpty() || password.IsEmpty())
            {
                throw new InvalidOperationException("A certificate path and password are required.");
            }

            byte[] rawData;
            if (Path.IsPathRooted(path))
            {
                if (!File.Exists(path))
                {
                    throw new FileNotFoundException($"Certificate file '{path}' was not found.", path);
                }

                rawData = File.ReadAllBytes(path);
            }
            else
            {
                var fileInfo = _fileProvider.GetFileInfo(path);
                if (!fileInfo.Exists)
                {
                    throw new FileNotFoundException($"Certificate file '{path}' was not found.", path);
                }

                using var stream = fileInfo.CreateReadStream();
                using var buffer = new MemoryStream();
                stream.CopyTo(buffer);
                rawData = buffer.ToArray();
            }

            return X509CertificateLoader.LoadPkcs12(
                rawData,
                password,
                X509KeyStorageFlags.MachineKeySet | X509KeyStorageFlags.EphemeralKeySet);
        }
    }
}

