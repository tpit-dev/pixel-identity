using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Playwright;

namespace Pixel.Identity.UI.Tests.PageModels
{
    internal class RegisterPage
    {
        private readonly IPage _page;

        /// <summary>
        /// constructor
        /// </summary>
        /// <param name="page"></param>
        public RegisterPage(IPage page)
        {
            _page = page;
        }

        /// <summary>
        /// Click the register button to navigate to registration page
        /// </summary>
        /// <returns></returns>
        public async Task GoToAsync()
        {           
            await _page.ClickAsync("#registerPageLink");
            await _page.WaitForURLAsync(new Regex(".*/Account/Register/*"), new PageWaitForURLOptions
            {
                WaitUntil = WaitUntilState.NetworkIdle,
                Timeout = 60000
            });
        }

        /// <summary>
        /// Fill out required details and click the register button to complete registration
        /// </summary>
        /// <param name="userEmail"></param>
        /// <param name="password"></param>
        /// <returns></returns>
        public async Task RegisterAsync(string userEmail, string password)
        {
            await _page.FillAsync("#Input_Email", userEmail);
            await _page.FillAsync("#Input_Password", password);
            await _page.FillAsync("#Input_ConfirmPassword", password);
            await _page.ClickAsync("#registerSubmit");
        }
    }
}
