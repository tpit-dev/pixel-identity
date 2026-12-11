using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NUnit.Framework;
using Pixel.Identity.UI.Tests.ComponentModels;
using Pixel.Identity.UI.Tests.Helpers;
using Pixel.Identity.UI.Tests.NUnit;
using Pixel.Identity.UI.Tests.PageModels.Roles;

namespace Pixel.Identity.UI.Tests
{
    [TestFixture, Order(40)]
    internal class RolesFixture : PageSessionTest
    {
        private static readonly string[] TestRoleNames =
        [
            "ui-identity-user",
            "ui-role-1", "ui-role-2"
        ];

        private readonly string _baseUrl;

        public RolesFixture()
        {
            _baseUrl = ConfigurationFactory.Create()["BaseUrl"];
        }

    
        [OneTimeSetUp]
        public async Task OneTimeSetup()
        {
            // Session cookies come from the shared storage state, so no login is needed here
            await Page.GotoAsync(_baseUrl);
            await Expect(Page.Locator("#signedInMenu")).ToBeVisibleAsync(new() { Timeout = 15_000 });
            await CleanupTestRolesAsync();
        }

        [OneTimeTearDown]
        public async Task OneTimeTearDown()
        {
            await CleanupTestRolesAsync();
        }

        private async Task CleanupTestRolesAsync()
        {
            var api = await CreateAdminApiContextAsync(Page);
            try
            {
                await TestDataManager.DeleteRolesAsync(api, _baseUrl, TestRoleNames);
            }
            finally
            {
                await api.DisposeAsync();
            }
        }

        /// <summary>
        /// Verify that it is possible to add new roles
        /// </summary>
        /// <param name="roleName">Name of the role to add</param>
        /// <returns></returns>
        [Test, Order(30)]
        [TestCase("ui-role-1")]
        [TestCase("ui-role-2")]
        public async Task Test_That_Can_Create_New_Roles(string roleName)
        {
            var listRolesPage = new ListRolesPage(Page);
            await listRolesPage.GoToAsync();
            var addRolesPage = new AddRolePage(Page);
            await addRolesPage.GoToAsync();
            await addRolesPage.CreateRole(roleName);
            await Expect(Page).ToHaveURLAsync(new Regex(".*/roles/list"));
        }
        
        /// <summary>
        /// Verify that it is not possible to add a duplicate role
        /// </summary>
        /// <param name="roleName">Duplicate role name</param>
        /// <returns></returns>
        [Order(35)]
        [TestCase("ui-role-1")]
        public async Task Test_That_Can_Not_Create_Duplicate_Roles(string roleName)
        {
            var listRolesPage = new ListRolesPage(Page);
            await listRolesPage.GoToAsync();
            var addRolesPage = new AddRolePage(Page);
            await addRolesPage.GoToAsync();
            await Page.FillAsync("#inputRoleName", roleName);
            await Page.ClickAsync("#btnCreate");
            await new DialogComponent(Page).ExpectErrorContainingAsync($"Role name '{roleName}' is already taken.");
            await Expect(Page).ToHaveURLAsync(new Regex(".*/roles/new"));
        }

        /// <summary>
        /// Verify that it is possible to search for roles
        /// </summary>
        /// <param name="searchFilter"></param>
        /// <param name="expectedRowCount"></param>
        /// <returns></returns>
        [Order(60)]
        [TestCase("ui-role-1", 1)]
        [TestCase("ui-role-missing", 0)]
        public async Task Test_That_Can_Search_Roles(string searchFilter, int expectedRowCount)
        {
            var listRolesPage = new ListRolesPage(Page);
            await listRolesPage.GoToAsync();
            await listRolesPage.SearchAsync(searchFilter);
            await Expect(listRolesPage.Rows).ToHaveCountAsync(expectedRowCount);
            await Expect(Page).ToHaveURLAsync(new Regex(".*/roles/list"));
        }
      
        /// <summary>
        /// Verify that it is possible to update a role name
        /// </summary>
        /// <param name="existingName"></param>
        /// <param name="newName"></param>
        /// <returns></returns>
        [Order(70)]
        [TestCase("ui-role-1", "ui-identity-user")]
        public async Task Test_That_Role_Name_Can_Be_Updated(string existingName, string newName)
        {
            var listRolesPage = new ListRolesPage(Page);
            await listRolesPage.GoToAsync();
            await listRolesPage.EditAsync(existingName);
            var editRolePage = new EditRolePage(Page);
            var result = await editRolePage.RenameRoleAsync(newName);
            Assert.That(result, Is.True);
            await listRolesPage.GoToAsync();
            await listRolesPage.SearchAsync(newName);
            await Expect(listRolesPage.Rows).ToHaveCountAsync(1);
        }

        /// <summary>
        /// Verify that it should not be possible to edit a role name to another existing role name
        /// </summary>
        /// <param name="existingName"></param>
        /// <param name="newName"></param>
        /// <returns></returns>
        [Order(80)]
        [TestCase("ui-role-2", "ui-identity-user")]
        public async Task Test_That_Role_Name_Can_Not_Be_Updated_To_Existing(string existingName, string newName)
        {
            var listRolesPage = new ListRolesPage(Page);
            await listRolesPage.GoToAsync();           
            await listRolesPage.EditAsync(existingName);
            var editRolePage = new EditRolePage(Page);
            var result = await editRolePage.RenameRoleAsync(newName);
            Assert.That(result, Is.False);          
        }

        /// <summary>
        /// Verify that it is possible to add a new claim to role
        /// </summary>
        /// <param name="roleName"></param>
        /// <param name="claimType"></param>
        /// <param name="claimValue"></param>
        /// <param name="includeInAccessToken"></param>
        /// <param name="includeInIdentityToken"></param>
        /// <returns></returns>
        [Order(90)]
        [TestCase("ui-identity-user", "read-write", "applications", true, false)]
        [TestCase("ui-identity-user", "read-write", "roles", true, false)]
        [TestCase("ui-identity-user", "read-write", "dummy", true, true)]
        public async Task Test_That_New_Claim_Can_Be_Added_To_Role(string roleName, string claimType, string claimValue, 
            bool includeInAccessToken, bool includeInIdentityToken)
        {
            var listRolesPage = new ListRolesPage(Page);
            await listRolesPage.GoToAsync();
            await listRolesPage.EditAsync(roleName);
            var editRolePage = new EditRolePage(Page);
            var result = await editRolePage.AddClaimAsync(claimType, claimValue, includeInAccessToken, includeInIdentityToken);
            Assert.That(result, Is.True);
        }
       
        /// <summary>
        /// Verify that it is possible to delete a claim from a role
        /// </summary>
        /// <param name="roleName"></param>
        /// <param name="claimType"></param>
        /// <param name="claimValue"></param>
        /// <returns></returns>
        [Order(100)]      
        [TestCase("ui-identity-user", "read-write", "dummy")]
        public async Task Test_That_Can_Delete_Claim_From_Role(string roleName, string claimType, string claimValue)
        {
            var listRolesPage = new ListRolesPage(Page);
            await listRolesPage.GoToAsync();
            await listRolesPage.EditAsync(roleName);
            var editRolePage = new EditRolePage(Page);
            var deletedCount = await editRolePage.DeleteClaimsAsync(claimType, claimValue);
            Assert.That(deletedCount, Is.EqualTo(1));
        }

        /// <summary>
        /// Verify that it is possible to edit an existing claim on role
        /// </summary>
        /// <param name="roleName"></param>
        /// <param name="claimType"></param>
        /// <param name="claimValue"></param>
        /// <param name="newClaimType"></param>
        /// <param name="newClaimValue"></param>
        /// <param name="newIncludeInAccessToken"></param>
        /// <param name="newIncludeInIdentityToken"></param>
        /// <returns></returns>
        [Order(110)]
        [TestCase("ui-identity-user", "read-write", "roles", "read-write", "scopes", true, false)]
        public async Task Test_That_Can_Edit_Claim_On_Role(string roleName, string claimType, string claimValue, 
            string newClaimType, string newClaimValue, bool newIncludeInAccessToken, bool newIncludeInIdentityToken)
        {
            var listRolesPage = new ListRolesPage(Page);
            await listRolesPage.GoToAsync();
            await listRolesPage.EditAsync(roleName);
            var editRolePage = new EditRolePage(Page);
            var editedCount = await editRolePage.EditClaimsAsync(claimType, claimValue, newClaimType, newClaimValue,
                newIncludeInAccessToken, newIncludeInIdentityToken);
            Assert.That(editedCount, Is.EqualTo(1));
        }

        /// <summary>
        /// Verify that it is possible to delete existing roles
        /// </summary>
        /// <param name="roleName"></param>
        /// <returns></returns>
        [Order(120)]
        [TestCase("ui-identity-user")]
        [TestCase("ui-role-2")]
        public async Task Test_That_Can_Delete_Roles(string roleName)
        {
            var listRolesPage = new ListRolesPage(Page);
            await listRolesPage.GoToAsync();
            await listRolesPage.SetPageSizeAsync("10");         
            var deleted = await listRolesPage.DeleteAsync(roleName);
            Assert.That(deleted, Is.True);
            await listRolesPage.SearchAsync(string.Empty);
            await listRolesPage.SearchAsync(roleName);
            await Expect(listRolesPage.Rows).ToHaveCountAsync(0);
            await Expect(Page).ToHaveURLAsync(new Regex(".*/roles/list"));
        }

        /// <summary>
        /// Verify that it should not be possible to delete a role which is assigned to a user
        /// </summary>
        /// <param name="roleName"></param>
        /// <returns></returns>
        [Ignore("To do")]
        [Order(130)]
        public async Task Test_That_Can_Not_Delete_Assigned_Roles(string roleName)
        {
            await Task.CompletedTask;
        }
    }
}
