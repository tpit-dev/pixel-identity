using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace Pixel.Identity.UI.Client.Components
{
    public partial class AddResourceDialog : ComponentBase
    {
        string _error;
        string _resource = string.Empty;

        [CascadingParameter]
        IMudDialogInstance MudDialog { get; set; }

        [Parameter]
        public IEnumerable<string> ExistingResources { get; set; }

        /// <summary>
        /// Close the dialog with resource as dialog result
        /// </summary>
        void AddNewResource()
        {
            if (!ExistingResources.Any(u => u.Equals(_resource)))
            {
                MudDialog.Close(DialogResult.Ok(_resource));
                return;
            }
            _error = "Resource is already added.";
        }

        /// <summary>
        /// Close the dialog without any result
        /// </summary>
        void Cancel() => MudDialog.Cancel();
    }
}
