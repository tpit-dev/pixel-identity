using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using Pixel.Identity.Shared.Request;
using Pixel.Identity.Shared.ViewModels;
using Pixel.Identity.UI.Client.Services;

namespace Pixel.Identity.UI.Client.Pages.Roles
{
    /// <summary>
    /// Component for displaying roles
    /// </summary>
    public partial class RoleList : ComponentBase
    {
        [Inject]
        public IUserRolesService Service { get; set; }

        [Inject]
        public IDialogService DialogService { get; set; }

        [Inject]
        public ISnackbar SnackBar { get; set; }

        [Inject]
        public NavigationManager Navigator { get; set; }
       
        private readonly int[] _pageSizeOptions = { 10, 20, 30, 40, 50 };
        private MudTable<UserRoleViewModel> _rolesTable;
        private GetRolesRequest _rolesRequest = new GetRolesRequest();
        private bool _resetCurrentPage;

        /// <summary>
        /// Get roles from api endpoint for the current page of the data table
        /// </summary>
        /// <param name="state"></param>
        /// <returns></returns>
        private async Task<TableData<UserRoleViewModel>> GetRolesDataAsync(TableState state, CancellationToken ct)
        {
            try
            {
                _rolesRequest.CurrentPage = _resetCurrentPage ? 1 : (state.Page + 1);
                _resetCurrentPage = false;
                _rolesRequest.PageSize = state.PageSize;
                var sessionPage = await Service.GetRolesAsync(_rolesRequest);

                return new TableData<UserRoleViewModel>
                {
                    Items = sessionPage.Items,
                    TotalItems = sessionPage.ItemsCount
                };
            }
            catch (Exception ex)
            {
                SnackBar.Add($"Error while retrieving roles.{ex.Message}", Severity.Error);
            }
            return new TableData<UserRoleViewModel>
            {
                Items = Enumerable.Empty<UserRoleViewModel>(),
                TotalItems = 0
            };
        }

        /// <summary>
        /// Refresh data for the search query
        /// </summary>
        /// <param name="text"></param>
        private void OnSearch(string text)
        {
            _rolesRequest.RoleFilter = string.Empty;
            if (!string.IsNullOrEmpty(text))
            {
                _rolesRequest.RoleFilter = text;
            }
            _resetCurrentPage = true;
            _rolesTable.ReloadServerData();
        }

        /// <summary>
        /// Navigate to the add role page
        /// </summary>
        protected void NavigateToAddRolePage()
        {
            Navigator.NavigateTo("roles/new");
        }

        /// <summary>
        /// Navigate to the edit role page
        /// </summary>
        /// <param name="role"></param>
        protected void NavigateToEditRolePage(UserRoleViewModel role)
        {
            Navigator.NavigateTo($"roles/edit/{role.RoleId}");
        }


        /// <summary>
        /// Permanently delete user from system. 
        /// </summary>
        /// <param name="userDetails"></param>
        /// <returns></returns>
        async Task DeleteRoleAsync(UserRoleViewModel userRole)
        {
            var dialogResult = await DialogService.ShowMessageBoxAsync("Warning", "Delete can't be undone !!",
                yesText: "Delete!", cancelText: "Cancel", options: new DialogOptions { FullWidth = true });
            if (dialogResult.GetValueOrDefault())
            {
                var result = await Service.DeleteRoleAsync(userRole.RoleName);
                if (result.IsSuccess)
                {
                    SnackBar.Add("Deleted successfully.", Severity.Success);
                    await _rolesTable.ReloadServerData();
                    return;
                }
                SnackBar.Add(result.ToString(), Severity.Error, config =>
                {
                    config.ShowCloseIcon = true;
                    config.RequireInteraction = true;
                });
            }
        }
    }
}
