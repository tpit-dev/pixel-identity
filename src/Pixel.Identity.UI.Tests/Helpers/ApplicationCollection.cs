using System;
using System.Collections.Generic;

namespace Pixel.Identity.UI.Tests.Helpers;


internal class Application
{
    /// <summary>
    /// Template to use while adding application
    /// </summary>
    public string FromTemplate { get; set; }

    /// <summary>
    /// Gets or sets the client identifier associated with the application.
    /// </summary>     
    public string ClientId { get; set; }

    /// <summary>
    /// Gets or set the client application type
    /// </summary>
    public string ApplicationType { get; set; }

    /// <summary>
    /// Gets or sets the application type associated with the application.
    /// </summary>      
    public string ClientType { get; set; }

    /// <summary>
    /// Gets or sets the client secret associated with the application.
    /// Note: depending on the application manager used when creating it,
    /// this property may be hashed or encrypted for security reasons.
    /// </summary>
    public string ClientSecret { get; set; }

    /// <summary>
    /// public key of the ECDSA private/public key pair used for client assertions
    /// </summary>
    public string JsonWebKeySet { get; set; }

    /// <summary>
    /// Gets or sets the consent type associated with the application.
    /// </summary>     
    public string ConsentType { get; set; }

    /// <summary>
    /// Gets or sets the display name associated with the application.
    /// </summary>      
    public string DisplayName { get; set; }

    /// <summary>
    /// Gets the permissions associated with the application.
    /// </summary>       
    public List<string> Permissions { get; set; } = new();

    /// <summary>
    /// Gets the callback URLs associated with the application.
    /// </summary>      
    public List<string> RedirectUris { get; set; } = new();


    /// <summary>
    /// Gets the logout callback URLs associated with the application.
    /// </summary>      
    public List<string> PostLogoutRedirectUris { get; set; } = new();

    /// <summary>
    /// Gets the requirements associated with the application.
    /// </summary>       
    public List<string> Requirements { get; set; } = new();

    /// <summary>
    /// Settings can be used to control the lifetime of access tokens, authorization codes, device codes,
    /// identity tokens, refresh tokens and user codes.
    /// </summary>
    public Dictionary<string, string> Settings { get; set; } = new(StringComparer.Ordinal);

}

internal static class ApplicationCollection
{
    private static readonly List<Application> Applications = new();

    static ApplicationCollection()
    {
        Applications.Add(new Application
        {
            FromTemplate = "Authorization Code Flow",
            ClientId = "ui-app-01",
            DisplayName = "UI App One",
            ApplicationType = "web",
            RedirectUris = new List<string> { "http://application-one/pauth/authentication/login-callback" },
            PostLogoutRedirectUris = new List<string> { "http://application-one/pauth/authentication/logout-callback" },
            Settings = new Dictionary<string, string> { { "AccessToken", "00:30:00" } }
        });
        Applications.Add(new Application
        {
            FromTemplate = "Client Credentials Flow",
            ClientId = "ui-app-03",
            DisplayName = "UI App Three",
            ClientSecret = "application-secret-three",
            ApplicationType = "native",

        });
        Applications.Add(new Application
        {
            FromTemplate = "Device Authorization Flow",
            ClientId = "ui-app-05",
            DisplayName = "UI App Five",
            ApplicationType = "web"

        });
        Applications.Add(new Application
        {
            FromTemplate = "Introspection",
            ClientId = "ui-app-07",
            DisplayName = "UI App Seven",
            ClientSecret = "application-secret-seven",
            ApplicationType = "web"

        });
        Applications.Add(new Application
        {
            FromTemplate = "None",
            ClientId = "ui-app-10",
            DisplayName = "UI App Ten",
            ClientType = "public",
            ConsentType = "explicit",
            ApplicationType = "web",
            RedirectUris = new List<string> { "http://application-ten/pauth/authentication/login-callback" },
            PostLogoutRedirectUris = new List<string> { "http://application-ten/pauth/authentication/logout-callback" },
            Permissions = new List<string> { "authorization", "end_session", "token", "authorization_code", "refresh_token" ,
                    "email", "profile", "roles", "code", "pkce"}
        });
        Applications.Add(new Application
        {
            FromTemplate = "None",
            ClientId = "ui-app-11",
            ApplicationType = "web",
            DisplayName = "UI App Eleven",
            ClientType = "confidential",
            ConsentType = "explicit",
            ClientSecret = "application-secret-eleven",
            JsonWebKeySet = """
                            -----BEGIN EC PRIVATE KEY-----
                            MHcCAQEEIMGxf/eMzKuW2F8KKWPJo3bwlrO68rK5+xCeO1atwja2oAoGCCqGSM49
                            AwEHoUQDQgAEI23kaVsRRAWIez/pqEZOByJFmlXda6iSQ4QqcH23Ir8aYPPX5lsV
                            nBsExNsl7SOYOiIhgTaX6+PTS7yxTnmvSw==
                            -----END EC PRIVATE KEY-----
                            """,
            Permissions = new List<string> { "introspection" }
        });        
    }

    public static IEnumerable<Application> GetAllApplications() => Applications;
}
