using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.WebUtilities;
using Pixel.Identity.Shared.Models;
using Pixel.Identity.Shared.Request;
using Pixel.Identity.Shared.Responses;
using Pixel.Identity.Shared.ViewModels;

namespace Pixel.Identity.UI.Client.Services
{
    /// <summary>
    /// Service contract for consuming roles api to manage roles
    /// </summary>
    public interface IUserRolesService
    {
        /// <summary>
        /// Get all the available roles
        /// </summary>
        /// <returns></returns>
        Task<PagedList<UserRoleViewModel>> GetRolesAsync(GetRolesRequest request);
    
        /// <summary>
        /// Get role given role name
        /// </summary>
        /// <param name="roleName"></param>
        /// <returns></returns>
        Task<UserRoleViewModel> GetRoleByIdAsync(string roleName);

        /// <summary>
        /// Add a new role
        /// </summary>
        /// <param name="userRoleViewModel"></param>
        /// <returns></returns>
        Task<OperationResult> CreateRoleAsync(UserRoleViewModel userRoleViewModel);

        /// <summary>
        /// Update role name to a new value
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        Task<OperationResult> UpdateRoleNameAsync(UpdateRoleNameRequest request);

        /// <summary>
        /// Delete an existing role with specified name
        /// </summary>
        /// <param name="roleName">Name of the role to delete</param>
        /// <returns></returns>
        Task<OperationResult> DeleteRoleAsync(string roleName);
               
        /// <summary>
        /// Assign role to a user
        /// </summary>
        /// <param name="userName">Name of the user to assign role to</param>
        /// <param name="rolesToAssign">Name of the role to assign</param>
        /// <returns></returns>
        Task<OperationResult> AssignRolesToUserAsync(string userName, IEnumerable<UserRoleViewModel> rolesToAssign);

        /// <summary>
        /// Remove role from a user
        /// </summary>
        /// <param name="userName">Name of the user for which role should be removed</param>
        /// <param name="rolesToRemove">Name of the role to remove</param>
        /// <returns></returns>
        Task<OperationResult> RemoveRolesFromUserAsync(string userName, IEnumerable<UserRoleViewModel> rolesToRemove);
    }

    /// <summary>
    /// Implementation of <see cref="IUserRolesService"/>
    /// </summary>
    public class UserRolesService : IUserRolesService
    {
        private readonly HttpClient _httpClient;
        
        /// <summary>
        /// constructor
        /// </summary>
        /// <param name="httpClient"></param>
        public UserRolesService(HttpClient httpClient)
        {
            _httpClient = httpClient;            
        }

        /// <inheritdoc/>
        public async Task<PagedList<UserRoleViewModel>> GetRolesAsync(GetRolesRequest request)
        {
            var queryStringParam = new Dictionary<string, string>
            {
                ["currentPage"] = request.CurrentPage.ToString(),
                ["pageSize"] = request.PageSize.ToString()
            };
            if (!string.IsNullOrEmpty(request.RoleFilter))
            {
                queryStringParam.Add("roleFilter", request.RoleFilter);
            }
            return await _httpClient.GetFromJsonAsync<PagedList<UserRoleViewModel>>(QueryHelpers.AddQueryString("api/roles", queryStringParam));
        }

        /// <inheritdoc/>
        public async Task<UserRoleViewModel> GetRoleByIdAsync(string roleId)
        {
            return await JsonSerializer.DeserializeAsync<UserRoleViewModel>
                      (await _httpClient.GetStreamAsync($"api/roles/{roleId}"), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        /// <inheritdoc/>
        public async Task<OperationResult> CreateRoleAsync(UserRoleViewModel userRoleViewModel)
        {
            var response = await _httpClient.PostAsJsonAsync("api/roles", userRoleViewModel);
            return await OperationResult.FromResponseAsync(response);
        }

        /// <inheritdoc/>
        public async Task<OperationResult> UpdateRoleNameAsync(UpdateRoleNameRequest request)
        {
            var response = await _httpClient.PutAsJsonAsync("api/roles", request);
            return await OperationResult.FromResponseAsync(response);
        }

        /// <inheritdoc/>
        public async Task<OperationResult> DeleteRoleAsync(string roleName)
        {
            var result = await _httpClient.DeleteAsync($"api/roles/{roleName}");          
            return await OperationResult.FromResponseAsync(result);            
        }
    
        /// <inheritdoc/>
        public async Task<OperationResult> AssignRolesToUserAsync(string userName, IEnumerable<UserRoleViewModel> rolesToAssign)
        {
            var request = new AddUserRolesRequest { UserName = userName, RolesToAdd = rolesToAssign.ToList() };
            var result = await _httpClient.PostAsJsonAsync("api/roles/assign", request);
            return await OperationResult.FromResponseAsync(result);
        }

        /// <inheritdoc/>
        public async Task<OperationResult> RemoveRolesFromUserAsync(string userName, IEnumerable<UserRoleViewModel> rolesToRemove)
        {
            var request = new RemoveUserRolesRequest { UserName = userName, RolesToRemove = rolesToRemove.ToList() };
            var result = await _httpClient.PostAsJsonAsync("api/roles/remove", request);
            return await OperationResult.FromResponseAsync(result);
        }    
    }
}
