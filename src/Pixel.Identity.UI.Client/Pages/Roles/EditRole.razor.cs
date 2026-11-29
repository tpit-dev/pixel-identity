using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using Pixel.Identity.Shared.ViewModels;
using Pixel.Identity.UI.Client.Components;
using Pixel.Identity.UI.Client.Services;

namespace Pixel.Identity.UI.Client.Pages.Roles
{
    /// <summary>
    /// Component to edit role
    /// </summary>
    public partial class EditRole : ComponentBase
    {
        [Inject]
        public IDialogService Dialog { get; set; }

        [Inject]
        public IUserRolesService UserRoleService { get; set; }

        [Inject]
        public IRoleClaimsService RoleClaimsService { get; set; }

        [Inject]
        public ISnackbar SnackBar { get; set; }

        [Parameter]
        public string Id { get; set; }

        UserRoleViewModel _model;

        bool _canEditRoleName;
        string _roleName = string.Empty;

        bool _hasErrors;
       
        /// <summary>
        /// Retrieve role details when role name parameter is set
        /// </summary>
        /// <returns></returns>
        protected override async Task OnParametersSetAsync()
        {
            _model = await GetRoleDetailsAsync(Id);
            _roleName = _model.RoleName;
        }

        /// <summary>
        /// Retrieve scope details given scope id
        /// </summary>
        /// <param name="scopeId"></param>
        /// <returns></returns>
        private async Task<UserRoleViewModel> GetRoleDetailsAsync(string roleId)
        {
            if (!string.IsNullOrEmpty(roleId))
            {
                try
                {
                    return await UserRoleService.GetRoleByIdAsync(roleId);
                }
                catch (Exception ex)
                {
                    _hasErrors = true;
                    SnackBar.Add($"Failed to retrieve role data for role : {roleId}. {ex.Message}", Severity.Error);
                }
            }
            else
            {
                _hasErrors = true;
                SnackBar.Add("No role specified to edit.", Severity.Error);
            }
            return null;
        }

        /// <summary>
        /// Toggle the state of canEditRoleName to enable or disable editing role name on ui
        /// </summary>
        void ToggleEditRoleName()
        {
            _canEditRoleName = !_canEditRoleName;

        }

        /// <summary>
        /// Update role name to a new value
        /// </summary>
        /// <returns></returns>
        async Task UpdateRoleNameAsync()
        {
            var result = await UserRoleService.UpdateRoleNameAsync(new() { RoleId = _model.RoleId, NewName = _model.RoleName });
            if (result.IsSuccess)
            {                
                SnackBar.Add("Updated successfully.", Severity.Success);              
                _model = await GetRoleDetailsAsync(Id);
                _roleName = _model.RoleName;
                ToggleEditRoleName();
                return;
            }
            SnackBar.Add(result.ToString(), Severity.Error);
        }

        /// <summary>
        /// Show a dialog to create and add a new claim to the role
        /// </summary>
        /// <returns></returns>
        async Task AddClaimAsync()
        {
            var parameters = new DialogParameters();
            parameters.Add("Owner", _model.RoleName);
            parameters.Add("ExistingClaims", _model.Claims);
            parameters.Add("Service", RoleClaimsService);
            var dialog = await Dialog.ShowAsync<AddClaimDialog>("Add Claim", parameters, new DialogOptions { MaxWidth = MaxWidth.ExtraLarge, CloseButton = true });
            var result = await dialog.Result;
            if (!result.Canceled && result.Data is ClaimViewModel claim)
            {
                _model.Claims.Add(claim);
                SnackBar.Add("Claim was added.", Severity.Success);
            }
        }

        /// <summary>
        /// Delete an existing claim from the role
        /// </summary>
        /// <param name="claim"></param>
        /// <returns></returns>
        async Task RemoveClaimAsync(ClaimViewModel claim)
        {
            if (_model.Claims.Contains(claim))
            {               
                var result = await RoleClaimsService.RemoveClaimAsync(_model.RoleName, claim);
                if (result.IsSuccess)
                {
                    _model.Claims.Remove(claim);
                    SnackBar.Add($"Claim {claim.Type}:{claim.Value} was removed.", Severity.Success);
                    return;
                }
                SnackBar.Add(result.ToString(), Severity.Error);              
            }
        }

        /// <summary>
        /// Update details of existing claim
        /// </summary>
        /// <param name="original"></param>
        /// <param name="modified"></param>
        /// <returns></returns>
        async Task<bool> UpdateClaimAsync(ClaimViewModel original, ClaimViewModel modified)
        {
            var result = await RoleClaimsService.UpdateClaimAsync(_model.RoleName, original, modified);
            if (result.IsSuccess)
            {
                SnackBar.Add("Claim was updated.", Severity.Success);
                return true;
            }
            SnackBar.Add(result.ToString(), Severity.Error);
            return false;
        }
    }
}
