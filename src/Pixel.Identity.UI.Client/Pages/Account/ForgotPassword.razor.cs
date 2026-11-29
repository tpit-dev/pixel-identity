using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using Pixel.Identity.Shared.Models;
using Pixel.Identity.UI.Client.Services;

namespace Pixel.Identity.UI.Client.Pages.Account
{
    public partial class ForgotPassword : ComponentBase
    {       
        [Inject]
        public ISnackbar SnackBar { get; set; }

        [Inject]
        public IAccountService AccountService { get; set; }

        ForgotPasswordModel _model = new (); 

        /// <summary>
        /// Send password reset link
        /// </summary>
        /// <returns></returns>
        async Task SendPasswordResetLinkAsync()
        {
            var result = await AccountService.SendPasswordResetLinkAsync(_model);
            if (result.IsSuccess)
            {
                SnackBar.Add("Please check your mail for password reset link.", Severity.Success);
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
