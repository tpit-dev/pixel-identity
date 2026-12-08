using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using OpenIddict.Validation.AspNetCore;
using Pixel.Identity.Shared.Models;

namespace Pixel.Identity.Core.Controllers
{
    /// <summary>
    /// Api endpoint for managing user account
    /// </summary>
    /// <typeparam name="TUser"></typeparam>
    [Route("api/[controller]")]
    [ApiController]
    public class AccountController<TUser, TKey> : Controller 
        where TUser : IdentityUser<TKey>, new()
        where TKey : IEquatable<TKey>
    {
        private readonly UserManager<TUser> _userManager;
        private readonly SignInManager<TUser> _signInManager;
        private readonly IEmailSender _emailSender;

        /// <summary>
        /// constructor
        /// </summary>
        /// <param name="userManager"></param>
        /// <param name="signInManager"></param>
        /// <param name="emailSender"></param>
        public AccountController(UserManager<TUser> userManager, SignInManager<TUser> signInManager, IEmailSender emailSender)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _emailSender = emailSender;
        }

        /// <summary>
        /// Send reset password link to user registered email address which can be used to 
        /// reset user password by the user.
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [AllowAnonymous]
        [HttpPost("password/sendresetlink")]
        public async Task<IActionResult> SendResetPasswordLink([FromBody] ForgotPasswordModel model)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);
            
            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null || !await _userManager.IsEmailConfirmedAsync(user))
            {
                // Don't reveal that the user does not exist or is not confirmed
                return Ok();
            }

            var code = await _userManager.GeneratePasswordResetTokenAsync(user);
            code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
            var callbackUrl = Url.Page("/Account/ResetPassword", pageHandler: null, 
                values: new { area = "Identity", code }, protocol: Request.Scheme);
            await _emailSender.SendEmailAsync(model.Email, "Reset Password",
                $"Please reset your password by <a href='{HtmlEncoder.Default.Encode(callbackUrl)}'>clicking here</a>.");

            return Ok();
        }

        /// <summary>
        /// Update user password to a new value
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
        [HttpPost("password/change")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordModel model)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);
            
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return this.NotFoundProblem("User could not be loaded.");
            }

            var changePasswordResult = await _userManager.ChangePasswordAsync(user, model.OldPassword, model.NewPassword);
            if (!changePasswordResult.Succeeded)
            {
                return this.IdentityValidationProblem(changePasswordResult);
            }
            await _signInManager.RefreshSignInAsync(user);               
            return Ok();
        }

        /// <summary>
        /// Check if user has a password
        /// </summary>
        /// <returns>true if user has password, false otherwise</returns>
        [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
        [HttpGet("haspassword")]
        public async Task<bool> HasPassword()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return false;
            }
            return await _userManager.HasPasswordAsync(user);
        }

        /// <summary>
        /// Update user password to a new value
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
        [HttpPost("password/set")]
        public async Task<IActionResult> SetPassword([FromBody] SetPasswordModel model)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);
            
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return this.NotFoundProblem("User could not be loaded.");
            }

            var hasPassword = await _userManager.HasPasswordAsync(user);
            if (hasPassword)
            {
                return this.ConflictProblem("Password is already set.");
            }

            var addPasswordResult = await _userManager.AddPasswordAsync(user, model.NewPassword);
            if (!addPasswordResult.Succeeded)
            {
                return this.IdentityValidationProblem(addPasswordResult);
            }

            await _signInManager.RefreshSignInAsync(user);
            return Ok();

        }

        /// <summary>
        /// Send a verification link to user registered email. User can click this link to verify
        /// the new email. Once verified email and name are automatically updated to new email value.
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
        [HttpPost("email/change")]
        public async Task<IActionResult> ChangeEmail([FromBody] ChangeEmailModel model)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);
            
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return this.NotFoundProblem("User could not be loaded.");
            }

            var email = await _userManager.GetEmailAsync(user);
            if (model.NewEmail == email)
                return this.BadRequestProblem("Email could not be changed.");
            
            var userId = await _userManager.GetUserIdAsync(user);
            var code = await _userManager.GenerateChangeEmailTokenAsync(user, model.NewEmail);
            code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
            var callbackUrl = Url.Page("/Account/ConfirmEmailChange", pageHandler: null,
                values: new { area = "Identity", userId, email = model.NewEmail, code },
                protocol: Request.Scheme);
            await _emailSender.SendEmailAsync(model.NewEmail, "Confirm your email",
                $"Please confirm your account by <a href='{HtmlEncoder.Default.Encode(callbackUrl)}'>clicking here</a>.");
            return Ok();

        }

        /// <summary>
        /// Resend email verification link
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [AllowAnonymous]
        [HttpPost("email/resendconfirm")]
        public async Task<IActionResult> ResendEmailConfirmation([FromBody] ResendEmailConfirmationModel model)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);
            
            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                return Ok(); // Don't reveal that email doesn't exist
            }

            var userId = await _userManager.GetUserIdAsync(user);
            var code = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
            var callbackUrl = Url.Page("/Account/ConfirmEmail", pageHandler: null,
                values: new { area = "Identity", userId, code }, protocol: Request.Scheme);
            await _emailSender.SendEmailAsync(model.Email, "Confirm your email",
                $"Please confirm your account by <a href='{HtmlEncoder.Default.Encode(callbackUrl)}'>clicking here</a>.");

            return Ok();
        }

        /// <summary>
        /// Delete user account
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>      
        [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
        [HttpPost("delete")]
        public async Task<IActionResult> DeleteAccount([FromBody] DeleteAccountModel model)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);
            
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return this.NotFoundProblem("User could not be loaded.");
            }
            
            if (await _userManager.CheckPasswordAsync(user, model.Password))
            {
                var result = await _userManager.DeleteAsync(user);
                await _userManager.GetUserIdAsync(user);
                if (!result.Succeeded)
                {
                    return Problem("Unexpected error occurred deleting user.");
                }

                await _signInManager.SignOutAsync();
                return Ok();
            }
            
            ModelState.AddModelError(string.Empty, "Incorrect password.");
            return ValidationProblem(ModelState);
        }
    }
}
