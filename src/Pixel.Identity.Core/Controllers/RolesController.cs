using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;
using Pixel.Identity.Shared;
using Pixel.Identity.Shared.Request;
using Pixel.Identity.Shared.Responses;
using Pixel.Identity.Shared.ViewModels;

namespace Pixel.Identity.Core.Controllers
{
    /// <summary>
    /// Api endpoint for managing asp.net identity roles.
    /// It must be inherited in DbStore plugin which should provide the desired TUser and TRole
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.CanManageRoles)]
    public class RolesController<TUser, TRole, TKey> : ControllerBase
        where TUser : IdentityUser<TKey>, new()
        where TRole : IdentityRole<TKey>, new()
        where TKey : IEquatable<TKey>
    {
        private readonly RoleManager<TRole> _roleManager;
        private readonly UserManager<TUser> _userManager;

        /// <summary>
        /// constructor
        /// </summary>
        /// <param name="roleManager">Asp.Net Identity <see cref="RoleManager{TRole}"/></param>
        /// <param name="userManager">Asp.Net Identity <see cref="UserManager{TUser}"/></param>
        public RolesController(RoleManager<TRole> roleManager, UserManager<TUser> userManager)
        {
            _roleManager = roleManager;
            _userManager = userManager;
        }

        /// <summary>
        /// Get the details of role given role name
        /// </summary>
        /// <param name="id">Name of the role</param>
        /// <returns></returns>
        [HttpGet("{id}")]
        public async Task<ActionResult<UserRoleViewModel>> Get(string id)
        {
            if (id.IsEmpty())
                return this.NotFoundProblem($"{id ?? ""} could not be located");
            
            var role = await _roleManager.FindByIdAsync(id);
            if (role == null)
                return this.NotFoundProblem($"{id} could not be located");
                
            var userRoleViewModel = new UserRoleViewModel(role.Id.ToString(), role.Name);
            var claims = await _roleManager.GetClaimsAsync(role);
            foreach (var claim in claims)
            {
                userRoleViewModel.Claims.Add(ClaimViewModel.FromClaim(claim));
            }
                
            return userRoleViewModel;
        }

        /// <summary>
        /// Get the available roles as a paging list i.e. n items at a time.
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public PagedList<UserRoleViewModel> GetAll([FromQuery] GetRolesRequest getRolesRequest)
        {
            var query = _roleManager.Roles;

            if (!string.IsNullOrWhiteSpace(getRolesRequest.RoleFilter))
            {
                query = query.Where(r => r.Name.Contains(getRolesRequest.RoleFilter));
            }

            var totalCount = query.Count();

            var roles = query
                .OrderBy(r => r.Name)
                .Skip(getRolesRequest.Skip)
                .Take(getRolesRequest.Take)
                .Select(r => new { r.Id, r.Name }) // Database projection: only fetches Id and Name columns
                .AsEnumerable()                    // Switch to client-side evaluation
                .Select(r => new UserRoleViewModel(r.Id?.ToString() ?? string.Empty, r.Name))
                .ToList();

            return new PagedList<UserRoleViewModel>(roles, totalCount, getRolesRequest.CurrentPage, getRolesRequest.PageSize);
        }

        /// <summary>
        /// Add a new role
        /// </summary>
        /// <param name="userRole">name of the role to add</param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddRoleAsync(UserRoleViewModel userRole)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);
            
            var result = await _roleManager.CreateAsync(new TRole { Name = userRole.RoleName });
            if (!result.Succeeded)
                return this.IdentityValidationProblem(result);
            
            var role = await _roleManager.FindByNameAsync(userRole.RoleName);
            foreach (var userClaim in userRole.Claims)
            {
                await _roleManager.AddClaimAsync(role, userClaim.ToClaim());
            }
            
            return Ok();
        }

        /// <summary>
        /// Update role name to a new value
        /// </summary>
        /// <param name="userRole"></param>
        /// <returns></returns>
        [HttpPut]
        public async Task<IActionResult> UpdateRoleNameAsync(UpdateRoleNameRequest request)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            var role = await _roleManager.FindByIdAsync(request.RoleId);
            if (role == null)
                return this.NotFoundProblem($"Failed to find role with Id : {request.RoleId}");

            // If the name is unchanged, no update needed
            if (string.Equals(role.Name, request.NewName, StringComparison.Ordinal))
                return Ok();

            var exists = await _roleManager.FindByNameAsync(request.NewName);
            if (exists != null && !exists.Id.Equals(role.Id))
                return this.ConflictProblem($"A role already exists with name {request.NewName}");

            var setNameResult = await _roleManager.SetRoleNameAsync(role, request.NewName);
            if (!setNameResult.Succeeded)
                return this.IdentityValidationProblem(setNameResult);

            var updateResult = await _roleManager.UpdateAsync(role);
            if (!updateResult.Succeeded)
                return this.IdentityValidationProblem(updateResult);

            return Ok();
        }


        [HttpDelete("{roleName}")]
        public async Task<IActionResult> Delete(string roleName)
        {
            if (string.IsNullOrEmpty(roleName))
                return this.BadRequestProblem("No role specified to delete");
            
            var role = await _roleManager.FindByNameAsync(roleName);
            if (role == null)
                return this.NotFoundProblem($"Role : {roleName} doesn't exist.");
            
            var users = await _userManager.GetUsersInRoleAsync(roleName);
            if (users.Count != 0)
                return this.ConflictProblem($"There are users with assigned role : {roleName}.");
            
            var result = await _roleManager.DeleteAsync(role);
            if (result.Succeeded)
            {
                return Ok();
            }
            
            return this.IdentityValidationProblem(result);
        }

        /// <summary>
        /// Add a new claim to a role
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpPost("add/claim")]
        public async Task<IActionResult> AddClaimToRole([FromBody] AddClaimRequest request)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);
            
            var role = await _roleManager.FindByNameAsync(request.Owner);
            if (role == null)
                return this.NotFoundProblem($"Role : {request.Owner} not found.");
            
            var claims = await _roleManager.GetClaimsAsync(role);
            if (claims.Any(_ => claims.Any(a => a.Type.Equals(request.ClaimToAdd.Type) && a.Value.Equals(request.ClaimToAdd.Value))))
            {
                return this.ConflictProblem("Claim already exists for role");
            }
            
            await _roleManager.AddClaimAsync(role, request.ClaimToAdd.ToClaim());
            return Ok();
        }

        /// <summary>
        /// Modify details of an existing claim on role
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpPost("update/claim")]
        public async Task<IActionResult> UpdateClaimForRole([FromBody] UpdateClaimRequest request)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);
            
            var role = await _roleManager.FindByNameAsync(request.Owner);
            if (role == null)
                return this.NotFoundProblem($"Role : {request.Owner} not found.");
            
            var claims = await _roleManager.GetClaimsAsync(role);
            var claimToRemove = claims.FirstOrDefault(c => c.Type.Equals(request.Original.Type) &&
                                                           c.Value.Equals(request.Original.Value));
            if (claimToRemove != null)
            {
                await _roleManager.RemoveClaimAsync(role, claimToRemove);
                await _roleManager.AddClaimAsync(role, request.Modified.ToClaim());
            }
            
            return Ok();
        }

        /// <summary>
        /// Delete an existing claim from a role
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpPost("delete/claim")]
        public async Task<IActionResult> RemoveClaimFromRole([FromBody] RemoveClaimRequest request)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);
            
            var role = await _roleManager.FindByNameAsync(request.Owner);
            if (role == null)
                return this.NotFoundProblem($"Role : {request.Owner} not found.");
            
            var claims = await _roleManager.GetClaimsAsync(role);
            var claimToRemove = claims.FirstOrDefault(a => a.Type.Equals(request.ClaimToRemove.Type) &&
                                                           a.Value.Equals(request.ClaimToRemove.Value));

            if (claimToRemove == null)
                return this.NotFoundProblem("Claim doesn't exist on role.");
            
            await _roleManager.RemoveClaimAsync(role, claimToRemove);
            return Ok();
        }

        /// <summary>
        /// Assign specified role to a given user
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpPost("assign")]
        public async Task<IActionResult> AssignRolesToUser([FromBody] AddUserRolesRequest request)
        {
            var user = await _userManager.FindByNameAsync(request.UserName);
            if (user == null)
                return this.NotFoundProblem("User doesn't exist");
            
            foreach (var role in request.RolesToAdd)
            {
                var isInRole = await _userManager.IsInRoleAsync(user, role.RoleName);
                if (!isInRole)
                {
                    await _userManager.AddToRoleAsync(user, role.RoleName);
                }
            }
            
            return Ok();
        }       

        /// <summary>
        /// Remove specified role from a given user
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpPost("remove")]
        public async Task<IActionResult> RemoveRolesFromUser([FromBody] RemoveUserRolesRequest request)
        {
            var user = await _userManager.FindByNameAsync(request.UserName);
            if (user == null)
                return this.NotFoundProblem("User doesn't exist");
            
            foreach (var role in request.RolesToRemove)
            {
                var isInRole = await _userManager.IsInRoleAsync(user, role.RoleName);
                if (isInRole)
                {
                    await _userManager.RemoveFromRoleAsync(user, role.RoleName);
                }
            }
            
            return Ok();
        }
    }
}
