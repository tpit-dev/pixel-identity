using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace Pixel.Identity.Core.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    [IdentityDefaultUi(typeof(ConfirmEmailModel<,>))]
    public abstract class ConfirmEmailModel : PageModel
    {
        [TempData]
        public string StatusMessage { get; set; }

        public virtual Task<IActionResult> OnGetAsync(string userId, string code) => throw new NotImplementedException();
    }

    public class ConfirmEmailModel<TUser, TKey> : ConfirmEmailModel 
        where TUser : IdentityUser<TKey>, new()
        where TKey : IEquatable<TKey>
    {
        private readonly UserManager<TUser> _userManager;
        private readonly ILogger<ConfirmEmailModel> _logger;

        public ConfirmEmailModel(UserManager<TUser> userManager, ILogger<ConfirmEmailModel> logger)
        {
            _userManager = userManager;
            _logger = logger;
        }

        public override async Task<IActionResult> OnGetAsync(string userId, string code)
        {
            if (userId == null || code == null)
            {
                return RedirectToPage("/Index");
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return NotFound($"Unable to load user with ID '{userId}'.");
            }

            code = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
            var result = await _userManager.ConfirmEmailAsync(user, code);
            if(result.Succeeded)
            {
                StatusMessage = "Thank you for confirming your email.";
                _logger.LogInformation("Email {emailId} was verified by user.", await _userManager.GetEmailAsync(user));
            }
            else
            {
                StatusMessage = "Error confirming your email.";
                _logger.LogWarning("Failed to verify email {emailId}", await _userManager.GetEmailAsync(user));
                _logger.LogError(String.Join(';', result.Errors));
            }
            return Page();
        }
    }
}
