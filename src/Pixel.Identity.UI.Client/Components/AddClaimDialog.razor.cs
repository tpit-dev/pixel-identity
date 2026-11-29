using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using Pixel.Identity.Shared.ViewModels;
using Pixel.Identity.UI.Client.Services;

namespace Pixel.Identity.UI.Client.Components
{
    public partial class AddClaimDialog : ComponentBase
    {
        string _error;
        ClaimViewModel _model = new ();

        [CascadingParameter]
        IMudDialogInstance MudDialog { get; set; }

        [Parameter]
        public IClaimsService Service { get; set; }

        [Parameter]
        public string Owner { get; set; }

        [Parameter]
        public IEnumerable<ClaimViewModel> ExistingClaims { get; set; }

        /// <summary>
        /// Close the dialog with model as dialog result
        /// </summary>
        async Task AddNewClaimAsync()
        {
            if (!ExistingClaims.Any(u => u.Type.Equals(_model.Type) && u.Value.Equals(_model.Value)))
            {
                //Don't try to add claim to role if role is not yet created.
                if (!string.IsNullOrEmpty(Owner))
                {
                    var result = await Service.AddClaimAsync(Owner, _model);
                    if (result.IsSuccess)
                    {
                        MudDialog.Close(DialogResult.Ok(_model));
                        return;
                    }
                    _error = result.ToString();
                    return;
                }
             
            }
            _error = $"Claim with type {_model.Type} already exists for role.";
        }

        /// <summary>
        /// Close the dialog without any result
        /// </summary>
        void Cancel() => MudDialog.Cancel();
    }
}
