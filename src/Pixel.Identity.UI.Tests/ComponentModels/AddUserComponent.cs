using System;
using System.Threading.Tasks;
using Microsoft.Playwright;
using Pixel.Identity.UI.Tests.Helpers;

namespace Pixel.Identity.UI.Tests.ComponentModels
{
    internal class AddUserComponent
    {
        private readonly IPage _page;
        private readonly DialogComponent _dialogComponent;

        /// <summary>
        /// constructor
        /// </summary>
        /// <param name="page"></param>
        public AddUserComponent(IPage page)
        {
            _page = page;
            _dialogComponent = new DialogComponent(page);
        }

        /// <summary>
        /// Fill user email and password on create new user dialog screen
        /// </summary>
        /// <param name="userDetails"></param>
        /// <returns></returns>
        public async Task FillNewUserDetails(User userDetails)
        {            
            var dialog = _page.Locator("div[role='dialog']");
            await dialog.Locator("#txtEmail").FillAsync(userDetails.Email);
            await dialog.Locator("#txtPassword").FillAsync(userDetails.Password);
            await dialog.Locator("#txtConfirmPassword").FillAsync(userDetails.Password);
        }

        /// <summary>
        /// Click Create button to submit the form
        /// </summary>
        /// <returns></returns>
        public async Task SumbitFormAsync()
        {
            var dialog = _page.Locator("div[role='dialog']");
            await dialog.Locator("#btnAddUser").ClickAsync();
        }

        /// <summary>
        /// Click Create button to submit the form
        /// </summary>
        /// <returns></returns>
        public async Task CloseDialogAsync()
        {
            var dialog = _page.Locator("div[role='dialog']");
            await dialog.Locator(".mud-dialog-title button").ClickAsync();
        }

        /// <summary>
        /// Check if a given error message is displayed on form
        /// </summary>
        /// <param name="errorMessage"></param>
        /// <returns></returns>
        public async Task<bool> HasErrorMessage(string errorMessage)
        {
            var dialog = _page.Locator("div[role='dialog']");
            try
            {
                await dialog.Locator("div.me-auto")
                    .GetByText(errorMessage, new LocatorGetByTextOptions { Exact = true })
                    .First
                    .WaitForAsync(new LocatorWaitForOptions
                    {
                        State = WaitForSelectorState.Visible,
                        Timeout = 5000
                    });
                return true;
            }
            catch (TimeoutException)
            {
                return false;
            }
        }

        /// <summary>
        /// Click Create button to submit the form and close notification
        /// </summary>
        /// <returns>true if user was created successfully else false</returns>
        public async Task<bool> SubmitAndCloseNotificationAsync()
        {             
            await _page.RunAndWaitForResponseAsync(async () =>
            {
                var dialog = _page.Locator("div[role='dialog']");
                await dialog.Locator("#btnAddUser").ClickAsync();
            }, response =>
            {
                return response.Url.EndsWith("api/users") && response.Request.Method == "POST";
            });

            return await _dialogComponent.EnsureSuccessAsync();           
        }

        /// <summary>
        /// Click Create button to submit the form and assert that an error snackbar containing the expected message appears
        /// </summary>
        public async Task SubmitAndExpectErrorContainingAsync(string expectedMessage)
        {
            await _page.RunAndWaitForResponseAsync(async () =>
            {
                var dialog = _page.Locator("div[role='dialog']");
                await dialog.Locator("#btnAddUser").ClickAsync();
            }, response =>
            {
                return response.Url.EndsWith("api/users") && response.Request.Method == "POST";
            });

            await _dialogComponent.ExpectErrorContainingAsync(expectedMessage);
        }
    }
}
