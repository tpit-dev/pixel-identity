using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using Pixel.Identity.Shared.ViewModels;
using Pixel.Identity.UI.Client.Services;

namespace Pixel.Identity.UI.Client.Components
{
    /// <summary>
    /// Dialog to create a new user
    /// </summary>
    public partial class AddUserDialog : ComponentBase
    {
        RegisterViewModel _model = new RegisterViewModel();

        [CascadingParameter]
        IMudDialogInstance MudDialog { get; set; }

        [Inject]
        IUsersService UsersService { get; set; }

        [Inject]
        public ISnackbar SnackBar { get; set; }

        /// <summary>
        /// Register a new user account with the application
        /// </summary>
        /// <returns></returns>
        public async Task AddUserAsync()
        {
            var result = await UsersService.CreateUserAsync(_model);
            if (result.IsSuccess)
            {
                SnackBar.Add("Used created successfully.", Severity.Success);
                MudDialog.Close(true);
                return;
            }
            SnackBar.Add(result.ToString(), Severity.Error, config =>
            {
                config.ShowCloseIcon = true;
                config.RequireInteraction = true;
            });
            MudDialog.Close(false);
        }
    }
}
