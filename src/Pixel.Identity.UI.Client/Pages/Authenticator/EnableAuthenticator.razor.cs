using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using Pixel.Identity.Shared.ViewModels;
using Pixel.Identity.UI.Client.Services;

namespace Pixel.Identity.UI.Client.Pages.Authenticator
{
    /// <summary>
    /// Component for setting up the authenticator for 2FA
    /// </summary>
    public partial class EnableAuthenticator : ComponentBase, IAsyncDisposable
    {
        
        [Inject]
        public IAuthenticatorService Service { get; set; }

        [Inject]
        public IJSRuntime Js { get; set; }

        [Inject]
        public NavigationManager Navigator { get; set; }

        [Inject]
        public ISnackbar SnackBar { get; set; }

        [Inject]
        public IDialogService DialogService { get; set; }

        EnableAuthenticatorViewModel _model = new();
        IJSObjectReference? _module;

        protected override async Task OnInitializedAsync()
        {
            try
            {
                var result = await Service.GetAuthenticatorSetupConfigurationAsync();         
                _model.SharedKey = result.SharedKey;
                _model.AuthenticatorUri = result.AuthenticatorUri;
            }
            catch (Exception ex)
            {
                SnackBar.Add(ex.Message, Severity.Error, config =>
                {
                    config.ShowCloseIcon = true;
                    config.RequireInteraction = true;
                });
            }
            await base.OnInitializedAsync();
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                _module = await Js.InvokeAsync<IJSObjectReference>("import", "./Pages/Authenticator/EnableAuthenticator.razor.js");               
            }
            await GenerateQrCodeAsync();

        }

        /// <summary>
        /// Enable the authenticator once user has completed the required setup steps
        /// </summary>
        /// <returns></returns>
        async Task EnableAuthenticatorAsync()
        {
            var result = await Service.EnableAuthenticatorAsync(_model.Code);
            if (!result.IsSuccess)
            {
                SnackBar.Add(result.ToString(), Severity.Error, config =>
                {
                    config.ShowCloseIcon = true;
                    config.RequireInteraction = true;
                });
                return;
            }
            await DialogService.ShowMessageBoxAsync("Success", "2FA is enabled and your account is more secure now. ");
            Navigator.NavigateTo("account/authenticator/manage");
        }

        public async Task GenerateQrCodeAsync()
        {
            if(_module is not null)
            {
                await _module.InvokeVoidAsync("generateQrCode");
                return;
            }
           await Task.CompletedTask;
        }        

        async ValueTask IAsyncDisposable.DisposeAsync()
        {
            if (_module is not null)
            {
                await _module.DisposeAsync();
            }
        }
    }
}
