using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace Pixel.Identity.Core.Controllers
{
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
    [Route("api/[controller]")]
    [ApiController]
    public class ExternalLoginsController<TUser, TKey> : Controller
        where TUser : IdentityUser<TKey>, new()
        where TKey : IEquatable<TKey>
    {
        private readonly UserManager<TUser> _userManager;
        private readonly SignInManager<TUser> _signInManager;
        private readonly IUserStore<TUser> _userStore;
        private readonly ILogger<ExternalLoginsController<TUser, TKey>> _logger;

        /// <summary>
        /// constructor
        /// </summary>
        /// <param name="userManager"></param>
        /// <param name="signInManager"></param>       
        public ExternalLoginsController(UserManager<TUser> userManager,
            SignInManager<TUser> signInManager, IUserStore<TUser> userStore,
            ILogger<ExternalLoginsController<TUser, TKey>> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _userStore = userStore;
            _logger = logger;
        }

        /// <summary>
        /// Get the external logins for user account
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> GetExternalLogins()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return this.NotFoundProblem("User could not be loaded.");
            }
            var currentLogins = await _userManager.GetLoginsAsync(user);
            return Ok(currentLogins);
        }
       
        /// <summary>
        /// Remove external login from user account
        /// </summary>
        /// <param name="loginProvider"></param>
        /// <param name="providerKey"></param>
        /// <returns></returns>
        [HttpDelete("{loginProvider}/{providerKey}")]
        public async Task<IActionResult> RemoveExternalLogin(string loginProvider, string providerKey, CancellationToken cancellationToken)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return this.NotFoundProblem("User could not be loaded.");
            }

            var currentLogins = await _userManager.GetLoginsAsync(user);
            var passwordHash = string.Empty;
            if (_userStore is IUserPasswordStore<TUser> userPasswordStore)
            {
                passwordHash = await userPasswordStore.GetPasswordHashAsync(user, cancellationToken);
            }

            var hasPassword = string.IsNullOrEmpty(passwordHash) ? "no password" : "local password";
            _logger.LogInformation($"User has {currentLogins.Count()} external logins and {hasPassword}");

            if(!string.IsNullOrEmpty(passwordHash) || currentLogins.Count > 1)
            {
                var result = await _userManager.RemoveLoginAsync(user, loginProvider, providerKey);
                if (!result.Succeeded)
                {
                    _logger.LogError($"Error while removing external login provider {loginProvider} for user {await _userManager.GetUserNameAsync(user)}." +
                        $"{String.Join(';', result.Errors)}");
                    return Problem($"Error while removing external login provider : {loginProvider}");
                }
                _logger.LogInformation($"External login {loginProvider} removed successfully for user {await _userManager.GetUserNameAsync(user)}");
                await _signInManager.RefreshSignInAsync(user);
                return Ok();
            }

            return Problem($"Error while removing external login provider : {loginProvider}");
        }
    }
}
