using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using Pixel.Identity.Shared.Models;
using Pixel.Identity.UI.Client.Services;

namespace Pixel.Identity.UI.Client.Pages.Account
{
    /// <summary>
    /// Component to resend email verification link
    /// </summary>
    public partial class ResendEmailConfirmation : ComponentBase
    {
        [Inject]
        public ISnackbar SnackBar { get; set; }

        [Inject]
        public IAccountService AccountService { get; set; }

        ResendEmailConfirmationModel _model = new ();

        /// <summary>
        /// Send password reset link
        /// </summary>
        /// <returns></returns>
        async Task ResendEmailConfirmationLinkAsync()
        {
            var result = await AccountService.ResendEmailConfirmationAsync(_model);
            if (result.IsSuccess)
            {
                SnackBar.Add("Please check your mail for email confirmation link.", Severity.Success);
                _model.Email = string.Empty;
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
