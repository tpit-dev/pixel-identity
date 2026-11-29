using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using Pixel.Identity.Shared.ViewModels;
using Pixel.Identity.UI.Client.Services;

namespace Pixel.Identity.UI.Client.Pages.Application
{
    /// <summary>
    /// Component to add new application details
    /// </summary>
    public partial class AddApplication : ComponentBase
    {
        [Inject]
        public IDialogService Dialog { get; set; }

        [Inject]
        public IApplicationService Service { get; set; }

        [Inject]
        public ISnackbar SnackBar { get; set; }

        [Inject]
        public IDialogService DialogService { get; set; }

        [Inject]
        public NavigationManager Navigator { get; set; }

        ApplicationViewModel _application = new ();

        Func<ApplicationPreset, string> _displayStringConverter = ci => ci.ToDisplayString();

        protected override void OnInitialized()
        {
            base.OnInitialized();
            _application.ApplyPreset(ApplicationPreset.AuthorizationCodeFlow);
        }

        void ApplyPreset(ApplicationPreset preset)
        {
            _application.ApplyPreset(preset);
        }

        /// <summary>
        /// Add new application details
        /// </summary>
        /// <returns></returns>
        async Task AddApplicationDetailsAsync()
        {
            if(_application.IsConfidentialClient)
            {
                await DialogService.ShowMessageBoxAsync("Information", "Store client secret safely as it can't be viewed later.",
                 "Ok", options: new DialogOptions { FullWidth = true });
            }
            var result = await Service.AddApplicationDescriptorAsync(_application);
            if (result.IsSuccess)
            {
                Navigator.NavigateTo("applications/list");
                SnackBar.Add("Added successfully.", Severity.Success);               
                return;
            }
            SnackBar.Add(result.ToString(), Severity.Error);
        }
    }
}
