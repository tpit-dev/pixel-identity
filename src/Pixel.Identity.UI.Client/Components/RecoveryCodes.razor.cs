using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using Pixel.Identity.UI.Client.Services;

namespace Pixel.Identity.UI.Client.Components
{
    public partial class RecoveryCodes : ComponentBase
    {

        List<string> _recoveryCodes = new List<string>();

        int _recoveryCodesCount;

        [Inject]
        public IAuthenticatorService Service { get; set; }

        [Inject]
        public ISnackbar SnackBar { get; set; }

        protected override async Task OnInitializedAsync()
        {
            try
            {
                _recoveryCodesCount = await Service.GetRecoveryCodesCountAsync();
               
            }
            catch (Exception ex)
            {
                SnackBar.Add(ex.Message, Severity.Error, config =>
                {
                    config.ShowCloseIcon = true;
                    config.RequireInteraction = true;
                });
            }
        }


        /// <summary>
        /// Generate new recovery codes 
        /// </summary>
        /// <returns></returns>
        async Task GenerateRecoveryCodesAsync()
        {
            try
            {
                var codes = await Service.GenerateRecoveryCodesAsync();
                _recoveryCodes.Clear();
                _recoveryCodes.AddRange(codes);
                _recoveryCodesCount = _recoveryCodes.Count;
            }
            catch(Exception ex)
            {
                SnackBar.Add(ex.Message, Severity.Error, config =>
                {
                    config.ShowCloseIcon = true;
                    config.RequireInteraction = true;
                });
            }
        }
    }
}
