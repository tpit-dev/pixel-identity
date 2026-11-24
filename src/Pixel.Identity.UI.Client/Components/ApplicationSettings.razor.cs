using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using Pixel.Identity.Shared.Helpers;

namespace Pixel.Identity.UI.Client.Components;

public partial class ApplicationSettings : ComponentBase
{
    IEnumerable<string> AllSettings { get; } = new List<string>(TokenLifeTimesHelper.TokenLifeTimeNames);
   
    [CascadingParameter]
    IMudDialogInstance MudDialog { get; set; }

    [Parameter]
    public IEnumerable<string> ConfiguredSettings { get; set; }

    string selectedSetting;
    string configuredValue;
    string error;

    void AddNewSetting()
    {
        if (string.IsNullOrEmpty(configuredValue))
        {
            error = "Value is required";
            return;
        }
        if(!TimeSpan.TryParse(configuredValue, out _ ))
        {
            error = "Failed to convert value to TimeSpan";
            return;
        }
        MudDialog.Close(DialogResult.Ok(new KeyValuePair<string, string>(TokenLifeTimesHelper.GetValueFromName(selectedSetting), configuredValue)));
    }  

    void Cancel() => MudDialog.Cancel();
}
