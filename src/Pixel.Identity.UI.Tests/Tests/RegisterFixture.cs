using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NUnit.Framework;
using Pixel.Identity.UI.Tests.Helpers;
using Pixel.Identity.UI.Tests.NUnit;
using Pixel.Identity.UI.Tests.PageModels;

namespace Pixel.Identity.UI.Tests;

[TestFixture, Order(10)]
internal class RegisterFixture : PageIsolationTest
{
    private static readonly User[] RegistrationUsers =
    [
        new("reg_acct_1@pixel.com", "tesT-reG-secreT-1"),
        new("reg_acct_2@pixel.com", "tesT-reG-secreT-2"),
        new("reg_acct_3@pixel.com", "tesT-reG-secreT-3"),
        new("reg_acct_4@pixel.com", "tesT-reG-secreT-4"),
        new("reg_acct_5@pixel.com", "tesT-reG-secreT-5")
    ];

    private static readonly User DuplicateRegistrationUser = new("dup_reg_acct@pixel.com", "tesT-reG-secreT-99");
    private readonly string _baseUrl;

    private static IEnumerable<User> GetRegistrationUsers() => RegistrationUsers;

    public RegisterFixture()
    {
        _baseUrl = ConfigurationFactory.Create()["BaseUrl"];
    }

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await CleanupRegisteredUsersAsync();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        await CleanupRegisteredUsersAsync();
    }

    private async Task CleanupRegisteredUsersAsync()
    {
        var api = await CreateAdminApiContextAsync();
        try
        {
            var emails = GetRegistrationUsers().Select(u => u.Email).Append(DuplicateRegistrationUser.Email);
            await TestDataManager.DeleteUsersAsync(api, _baseUrl, emails);
        }
        finally
        {
            await api.DisposeAsync();
        }
    }
    /// <summary>
    /// Validate that email shows a validation error when the entered value is not a valid email.
    /// </summary>
    /// <returns></returns>
    [Test, Order(1)]
    public async Task Validate_That_UserEmail_Requires_Valid_Email()
    {
        await Page.GotoAsync(_baseUrl);
        var registrationPage = new RegisterPage(Page);
        await registrationPage.GoToAsync();
        await registrationPage.RegisterAsync("invalid-email-id", "secret");
        await Expect(Page.Locator("#Input_Email-error")).ToHaveTextAsync("The Email field is not a valid e-mail address.");       
    }

    /// <summary>
    /// Validate that user email and credentials are required for registration
    /// </summary>
    /// <returns></returns>
    [Test, Order(2)]
    public async Task Validate_That_UserEmail_And_Credentials_Are_Required()
    {
        var registrationPage = new RegisterPage(Page);
        await registrationPage.GoToAsync(_baseUrl);
        await registrationPage.RegisterAsync(string.Empty, string.Empty);
        await Expect(Page.Locator("#Input_Email-error")).ToHaveTextAsync("The Email field is required.");
        await Expect(Page.Locator("#Input_Password-error")).ToHaveTextAsync("The Password field is required.");
    }


    /// <summary>
    /// Validate that password requires minimum number of characters as configured by policy.
    /// This is validate on client side
    /// </summary>
    /// <returns></returns>
    [Test, Order(3)]
    public async Task Validate_That_Password_Requires_Configured_Minimum_Length()
    {
        var registrationPage = new RegisterPage(Page);
        await registrationPage.GoToAsync(_baseUrl);
        // Default configuration is to have minimum of 6 chars 
        await registrationPage.RegisterAsync("invalid-email-id", "aaaaa");
        await Expect(Page.Locator("#Input_Password-error")).ToHaveTextAsync("The Password must be at least 6 and at max 100 characters long.");
    }

    /// <summary>
    /// Validate that password field enforces uppercase, lowercase and digit requirements configured by policy.
    /// By default, password requires 1 lowercase, 1 uppercase and 1 digit and a non alphanumeric.     
    /// </summary>
    /// <returns></returns>
    [Test, Order(4)]
    public async Task Validate_That_Password_Requires_UpperCase_LowerCase_And_Digit()
    {
        var registrationPage = new RegisterPage(Page);
        await registrationPage.GoToAsync(_baseUrl);
        // Default configuration is to have minimum of 6 chars 
        await registrationPage.RegisterAsync("test@pixel.com", "aaaaaaa");
        await Expect(Page.Locator("#registerForm>div.text-danger li:nth-child(1)")).ToHaveTextAsync("Passwords must have at least one non alphanumeric character.");
        await Expect(Page.Locator("#registerForm>div.text-danger li:nth-child(2)")).ToHaveTextAsync("Passwords must have at least one digit ('0'-'9').");
        await Expect(Page.Locator("#registerForm>div.text-danger li:nth-child(3)")).ToHaveTextAsync("Passwords must have at least one uppercase ('A'-'Z').");

    }

    /// <summary>
    /// Validate that account can be registerd by providing a valid email and password that matches configured policy.   
    /// </summary>
    /// <returns></returns>
    [Test, Order(5)]
    [TestCaseSource(nameof(GetRegistrationUsers))]
    public async Task Validate_That_Can_Register_Account(User user)
    {
        var registrationPage = new RegisterPage(Page);       
        await registrationPage.GoToAsync(_baseUrl, includeLoginReturnUrl: true);
        await registrationPage.RegisterAsync(user.Email, user.Password);     
        //After login, user should be able to see home, profile, logins and authenticator link without
        //any additional claims
        await Expect(Page.Locator("#signedInMenu")).ToBeVisibleAsync(new() { Timeout = 15_000 });
        await Expect(Page).ToHaveURLAsync(new Regex($"^{Regex.Escape(_baseUrl.TrimEnd('/'))}/?$"));
        await Expect(Page.Locator("nav a")).ToHaveCountAsync(4);
    }

    /// <summary>
    /// Validate that account can not be registered again with an existing email
    /// </summary>
    /// <returns></returns>
    [Test, Order(6)]
    public async Task Validate_That_Can_Not_Register_Account_With_Existing_Email()
    {
        var api = await CreateAdminApiContextAsync();
        try
        {
            await TestDataManager.DeleteUsersAsync(api, _baseUrl, [DuplicateRegistrationUser.Email]);
            await TestDataManager.SeedUsersAsync(api, _baseUrl, [DuplicateRegistrationUser]);
        }
        finally
        {
            await api.DisposeAsync();
        }

        var registrationPage = new RegisterPage(Page);
        await registrationPage.GoToAsync(_baseUrl);
        await registrationPage.RegisterAsync(DuplicateRegistrationUser.Email, DuplicateRegistrationUser.Password);
        await Expect(Page.Locator("#registerForm>div.text-danger li")).ToHaveTextAsync($"Username '{DuplicateRegistrationUser.Email}' is already taken.");
    }
}
