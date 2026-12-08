using System.Text;
using System.Text.Encodings.Web;
using MapsterMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using OpenIddict.Validation.AspNetCore;
using Pixel.Identity.Shared;
using Pixel.Identity.Shared.Request;
using Pixel.Identity.Shared.Responses;
using Pixel.Identity.Shared.ViewModels;

namespace Pixel.Identity.Core.Controllers
{
    /// <summary>
    /// Api endpoint for managing asp.net identity users
    /// It must be inherited in DbStore plugin which should provide the desired TUser
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]    
    public class UsersController<TUser, TKey> : Controller
        where TUser : IdentityUser<TKey>, new()
        where TKey :  IEquatable<TKey>
    {
        private readonly IMapper _mapper;
        private readonly UserManager<TUser> _userManager;
        private readonly IUserStore<TUser> _userStore;
        private readonly IUserEmailStore<TUser> _emailStore;
        private readonly ILogger<UsersController<TUser, TKey>> _logger;
        private readonly IEmailSender _emailSender;

        /// <summary>
        /// constructor
        /// </summary>
        /// <param name="mapper">Implementation of <see cref="IMapper"/> for mapping models</param>
        /// <param name="userManager">Asp.Net Identity <see cref="UserManager{TUser}"/></param>
        public UsersController(ILogger<UsersController<TUser, TKey>> logger, IMapper mapper, UserManager<TUser> userManager, 
            IUserStore<TUser> userStore, IEmailSender emailSender)
        {
            _logger = logger;
            _mapper = mapper;
            _userManager = userManager;
            _userStore = userStore;
            _emailStore = GetEmailStore();
            _emailSender = emailSender;
        }

        IUserEmailStore<TUser> GetEmailStore()
        {
            if (!_userManager.SupportsUserEmail)
            {
                throw new NotSupportedException("The default UI requires a user store with email support.");
            }
            return (IUserEmailStore<TUser>)_userStore;
        }

        /// <summary>
        /// Get the available users as a paging list i.e. n items at a time.
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpGet]
        [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.CanManageUsers)]
        public PagedList<UserDetailsViewModel> GetAll([FromQuery] GetUsersRequest request)
        {
            var query = _userManager.Users;

            if (!string.IsNullOrWhiteSpace(request.UsersFilter))
            {
                var filter = request.UsersFilter.Trim();
                query = query.Where(u => u.UserName.Contains(filter) || u.Email.Contains(filter));
            }

            var totalCount = query.Count();

            var users = query
                .OrderBy(u => u.UserName)
                .Skip(request.Skip)
                .Take(request.Take)
                .ToList();

            var userDetails = _mapper.Map<List<UserDetailsViewModel>>(users);

            return new PagedList<UserDetailsViewModel>
            {
                Items = userDetails,
                ItemsCount = totalCount,
                CurrentPage = request.CurrentPage,
                PageCount = request.PageSize
            };
        }

        /// <summary>
        /// Get the details of a user given user name
        /// </summary>
        /// <param name="userName"></param>
        /// <returns></returns>       
        [HttpGet("name/{userName}")]
        public async Task<ActionResult<UserDetailsViewModel>> GetUserByName(string userName)
        {
            var user = await _userManager.FindByNameAsync(userName);
            if (user == null)
            {
                return this.NotFoundProblem($"User with name : {userName} doesn't exist.");
            }

            var roles = await _userManager.GetRolesAsync(user);
            var claims = await _userManager.GetClaimsAsync(user);

            var userDetails = _mapper.Map<UserDetailsViewModel>(user);

            userDetails.UserRoles.AddRange(roles.Select(r => new UserRoleViewModel(r)));
            userDetails.UserClaims.AddRange(claims.Select(ClaimViewModel.FromClaim));

            return userDetails;
        }
        
        [HttpGet("id/{userId}")]
        public async Task<ActionResult<UserDetailsViewModel>> GetUserById(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return this.NotFoundProblem($"User with Id : {userId} doesn't exist");
            }

            var roles = await _userManager.GetRolesAsync(user);
            var claims = await _userManager.GetClaimsAsync(user);

            var userDetails = _mapper.Map<UserDetailsViewModel>(user);
            userDetails.UserRoles.AddRange(roles.Select(r => new UserRoleViewModel(r)));
            userDetails.UserClaims.AddRange(claims.Select(ClaimViewModel.FromClaim));

            return userDetails;
        }

        [HttpPost("lock")]
        [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.CanManageUsers)]
        public async Task<IActionResult> LockUserAsync([FromBody] string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return this.NotFoundProblem($"User with Id : {userId} doesn't exist");
            
            await _userManager.SetLockoutEnabledAsync(user, true);
            await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.Now.AddDays(90));
            await _userManager.UpdateSecurityStampAsync(user);
            
            return Ok();
        }

        [HttpPost("unlock")]
        [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.CanManageUsers)]
        public async Task<IActionResult> UnlockUserAsync([FromBody] string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return BadRequest("User ID is required.");
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return this.NotFoundProblem($"User with Id : {userId} doesn't exist");
            }

            var lockoutResult = await _userManager.SetLockoutEndDateAsync(user, null);
            if (!lockoutResult.Succeeded)
            {
                return this.IdentityValidationProblem(lockoutResult);
            }

            var resetFailedCountResult = await _userManager.ResetAccessFailedCountAsync(user);
            if (!resetFailedCountResult.Succeeded)
            {
                return this.IdentityValidationProblem(resetFailedCountResult);
            }

            return Ok();
        }

        /// <summary>
        /// Add a new user
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.CanManageUsers)]
        public async Task<IActionResult> AddUserAsync([FromBody] RegisterViewModel model, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState);
            }

            var user = new TUser();
            await _userStore.SetUserNameAsync(user, model.Email, cancellationToken);
            await _emailStore.SetEmailAsync(user, model.Email, cancellationToken);

            var result = await _userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded)
            {
                return this.IdentityValidationProblem(result);
            }

            _logger.LogInformation("User created a new account with password.");

            var userId = await _userManager.GetUserIdAsync(user);
            var code = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));

            var callbackUrl = Url.Page(
                "/Account/ConfirmEmail",
                pageHandler: null,
                values: new { area = "Identity", userId, code, returnUrl = Url.Content("~/") },
                protocol: Request.Scheme);

            await _emailSender.SendEmailAsync(
                model.Email,
                "Confirm your email",
                $"Please confirm your account by <a href='{HtmlEncoder.Default.Encode(callbackUrl)}'>clicking here</a>.");

            return Ok();
        }

        /// <summary>
        /// Update users details like
        /// </summary>
        /// <param name="userDetails"></param>
        /// <returns></returns>
        [HttpPost("{userId}")]
        [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.CanManageUsers)]
        public async Task<IActionResult> Post(string userId, UserDetailsViewModel userDetails)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return this.BadRequestProblem("User ID is required.");
            }

            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState);
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user is null)
            {
                return this.NotFoundProblem($"User with Id : {userId} doesn't exist");
            }

            // Done on purpose: email is used for both username and email
            user.UserName = userDetails.Email;
            user.Email = userDetails.Email;
            user.EmailConfirmed = true;
            user.LockoutEnabled = userDetails.LockoutEnabled;
            user.PhoneNumber = userDetails.PhoneNumber;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                return this.IdentityValidationProblem(result);
            }

            return Ok();
        }

        [HttpDelete("{userName}")]
        [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.CanManageUsers)]
        public async Task<IActionResult> Delete(string userName)
        {
            if (string.IsNullOrWhiteSpace(userName))
                return this.BadRequestProblem("UserName is required.");

            var user = await _userManager.FindByNameAsync(userName);
            if (user is null)
                return this.NotFoundProblem($"User with name '{userName}' doesn't exist.");

            var result = await _userManager.DeleteAsync(user);
            if (!result.Succeeded)
                return this.IdentityValidationProblem(result);

            return Ok();
        }

        [HttpPost("add/claim")]
        [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.CanManageUsers)]
        public async Task<IActionResult> AddUserClaim([FromBody] AddClaimRequest request)
        {
            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState);
            }

            var user = await _userManager.FindByNameAsync(request.Owner);
            if (user is null)
            {
                return this.NotFoundProblem($"User : {request.Owner} not found.");
            }

            var claims = await _userManager.GetClaimsAsync(user);
            if (claims.Any(c => c.Type.Equals(request.ClaimToAdd.Type) && c.Value.Equals(request.ClaimToAdd.Value)))
            {
                return this.ConflictProblem("Claim already exists for user.");
            }

            var result = await _userManager.AddClaimAsync(user, request.ClaimToAdd.ToClaim());
            if (!result.Succeeded)
            {
                return this.IdentityValidationProblem(result);
            }

            return Ok();
        }

        [HttpPost("update/claim")]
        [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.CanManageUsers)]
        public async Task<IActionResult> UpdateUserClaim([FromBody] UpdateClaimRequest request)
        {
            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState);
            }

            var user = await _userManager.FindByNameAsync(request.Owner);
            if (user is null)
            {
                return this.NotFoundProblem($"User : {request.Owner} not found.");
            }

            var claims = await _userManager.GetClaimsAsync(user);
            var existingClaim = claims.FirstOrDefault(c => c.Type.Equals(request.Original.Type)
                                                           && c.Value.Equals(request.Original.Value));
            if (existingClaim is null)
            {
                return this.NotFoundProblem("Claim doesn't exist for user.");
            }

            var result = await _userManager.ReplaceClaimAsync(user, existingClaim, request.Modified.ToClaim());
            if (!result.Succeeded)
            {
                return this.IdentityValidationProblem(result);
            }

            return Ok();
        }

        [HttpPost("delete/claim")]
        [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.CanManageUsers)]
        public async Task<IActionResult> DeleteUserClaim([FromBody] RemoveClaimRequest request)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            var user = await _userManager.FindByNameAsync(request.Owner);
            if (user is null)
                return this.NotFoundProblem($"User : {request.Owner} not found.");

            var claims = await _userManager.GetClaimsAsync(user);
            var claimToRemove = claims.FirstOrDefault(c => c.Type.Equals(request.ClaimToRemove.Type) &&
                                                           c.Value.Equals(request.ClaimToRemove.Value));
            if (claimToRemove is null)
                return this.NotFoundProblem("Claim doesn't exist for user.");

            var result = await _userManager.RemoveClaimAsync(user, claimToRemove);
            if (!result.Succeeded)
                return this.IdentityValidationProblem(result);

            return Ok();
        }
    }
}
