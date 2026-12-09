using System;
using System.Threading.Tasks;
using Microsoft.Playwright;
using Pixel.Identity.UI.Tests.ComponentModels;

namespace Pixel.Identity.UI.Tests.PageModels.Applications;

internal class EditApplicationPage : ApplicationPage
{
    private readonly DialogComponent _dialogComponent;

    public EditApplicationPage(IPage page) : base(page)
    {
        _dialogComponent = new DialogComponent(page);
    }

    /// <summary>
    /// Navigate to edit application page
    /// </summary>
    /// <param name="baseUrl">Base URL of the identity application</param>
    /// <param name="clientId">ClientId of the application to edit</param>
    /// <returns></returns>
    public async Task GoToAsync(string baseUrl, string clientId)
    {
        await Page.GotoAsync($"{baseUrl.TrimEnd('/')}/applications/edit/{Uri.EscapeDataString(clientId)}");
    }

    /// <summary>
    /// Click Update button and close success alert
    /// </summary>
    /// <returns></returns>
    public async Task Submit()
    {
        await Page.Locator("button[type='submit']").ClickAsync();
        await _dialogComponent.ExpectSuccessAsync();
    }
}

