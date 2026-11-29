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

    string _selectedSetting;
    string _configuredValue;
    string _error;

    void AddNewSetting()
    {
        if (string.IsNullOrEmpty(_configuredValue))
        {
            _error = "Value is required";
            return;
        }
        if(!TimeSpan.TryParse(_configuredValue, out _ ))
        {
            _error = "Failed to convert value to TimeSpan";
            return;
        }
        MudDialog.Close(DialogResult.Ok(new KeyValuePair<string, string>(TokenLifeTimesHelper.GetValueFromName(_selectedSetting), _configuredValue)));
    }  

    void Cancel() => MudDialog.Cancel();
}
