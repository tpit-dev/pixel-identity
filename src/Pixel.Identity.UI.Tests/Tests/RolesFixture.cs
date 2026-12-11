using System;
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
        private static readonly string[] SeededPaginationRoleNames =
        [
            "role-3", "role-4", "role-5", "role-6", "role-7",
            "role-8", "role-9", "role-10", "role-11"
        ];

        private static readonly string[] TestRoleNames =
        [
            "IdentityUser",
            "role-1", "role-2", "role-3", "role-4", "role-5",
            "role-6", "role-7", "role-8", "role-9", "role-10", "role-11"
        ];

        private readonly string _baseUrl;
        private bool _paginationRolesSeeded;
        private int _baselineRoleCount;
        private const int CreatedAndSeededRoleCount = 11;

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
            _baselineRoleCount = await GetRoleTotalCountAsync();
        }

        private async Task<int> GetRoleTotalCountAsync()
        {
            var api = await CreateAdminApiContextAsync(Page);
            try
            {
                return await TestDataManager.GetTotalCountAsync(api, _baseUrl, "api/roles");
            }
            finally
            {
                await api.DisposeAsync();
            }
        }

        [OneTimeTearDown]
        public async Task OneTimeTearDown()
        {
            await CleanupTestRolesAsync();
        }

        private async Task<bool> EnsurePaginationRolesSeededAsync()
        {
            if (_paginationRolesSeeded)
            {
                return false;
            }

            await SeedPaginationRolesAsync();
            _paginationRolesSeeded = true;
            return true;
        }

        private async Task SeedPaginationRolesAsync()
        {
            var api = await CreateAdminApiContextAsync(Page);
            try
            {
                await TestDataManager.SeedRolesAsync(api, _baseUrl, SeededPaginationRoleNames);
            }
            finally
            {
                await api.DisposeAsync();
            }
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
        /// Verify that it is possible to open add role page by clicking on + icon on list role page
        /// </summary>
        /// <returns></returns>
        [Test, Order(10)]
        public async Task Test_That_Can_Open_AddNew_Page()
        {
            var listRolesPage = new ListRolesPage(Page);
            await listRolesPage.GoToAsync();
            await listRolesPage.AddNew();
            await Expect(Page).ToHaveURLAsync(new Regex(".*/roles/new"));
        }

        /// <summary>
        /// Verify that it is not possible to navigate to next page when table doesn't have
        /// enough rows.
        /// </summary>
        /// <returns></returns>
        [Test, Order(15)]
        public async Task Test_That_Can_Not_NavigateToNext_When_Only_Single_Page_Available()
        {
            Assume.That(_baselineRoleCount, Is.LessThanOrEqualTo(10), "Store already has more than one page of roles.");
            var listRolesPage = new ListRolesPage(Page);
            await listRolesPage.GoToAsync();
            await Expect(listRolesPage.Rows).ToHaveCountAsync(_baselineRoleCount);
            await Expect(listRolesPage.NextPageButton).ToBeDisabledAsync();
            await Expect(Page).ToHaveURLAsync(new Regex(".*/roles/list"));
        }

        /// <summary>
        /// Verify that it is not possible to navigate to previous page when current page is first page
        /// </summary>
        /// <returns></returns>
        [Test, Order(20)]
        public async Task Test_That_Can_Not_NavigateToPrevious_When_Currently_On_First_Page()
        {
            var listRolesPage = new ListRolesPage(Page);
            await listRolesPage.GoToAsync();
            await Expect(listRolesPage.PreviousPageButton).ToBeDisabledAsync();
            await Expect(Page).ToHaveURLAsync(new Regex(".*/roles/list"));
        }

        /// <summary>
        /// Verify that it is possible to add new roles
        /// </summary>
        /// <param name="roleName">Name of the role to add</param>
        /// <returns></returns>
        [Test, Order(30)]
        [TestCase("role-1")]
        [TestCase("role-2")]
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
        [TestCase("role-1")]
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
        /// Verify that it is possible to navigate to next page when there is more than 1 page available
        /// </summary>
        /// <returns></returns>
        [Test, Order(40)]
        public async Task Test_That_Can_NavigateToNext_When_Multiple_Pages_Are_Available()
        {
            var seeded = await EnsurePaginationRolesSeededAsync();
            var expectedSecondPageCount = Math.Min(_baselineRoleCount + CreatedAndSeededRoleCount - 10, 10);
            var listRolesPage = new ListRolesPage(Page);
            await listRolesPage.GoToAsync(forceReload: seeded);
            await Expect(listRolesPage.Rows).ToHaveCountAsync(10);
            await Expect(listRolesPage.NextPageButton).ToBeEnabledAsync();
            await listRolesPage.NavigateToNextAsync();
            await Expect(listRolesPage.Rows).ToHaveCountAsync(expectedSecondPageCount);
            await Expect(Page).ToHaveURLAsync(new Regex(".*/roles/list"));
        }

        /// <summary>
        /// Verify that it is possible to navigate to previous page when current page is not first page
        /// </summary>
        /// <returns></returns>
        [Test, Order(45)]
        public async Task Test_That_Can_NavigateToPrevious_If_Not_On_First_Page()
        {
            var seeded = await EnsurePaginationRolesSeededAsync();
            var expectedSecondPageCount = Math.Min(_baselineRoleCount + CreatedAndSeededRoleCount - 10, 10);
            var listRolesPage = new ListRolesPage(Page);
            await listRolesPage.GoToAsync(forceReload: seeded);
            await listRolesPage.NavigateToNextAsync();
            await Expect(listRolesPage.Rows).ToHaveCountAsync(expectedSecondPageCount);
            await Expect(listRolesPage.PreviousPageButton).ToBeEnabledAsync();
            await listRolesPage.NavigateToPreviousAsync();
            await Expect(listRolesPage.Rows).ToHaveCountAsync(10);
            await Expect(Page).ToHaveURLAsync(new Regex(".*/roles/list"));
        }

        /// <summary>
        /// Verify that it is possible to change page size
        /// </summary>
        /// <param name="pageSize"></param>
        /// <returns></returns>
        [Order(50)]
        [TestCase("20")]
        [TestCase("10")]
        public async Task Test_That_Can_ChangePageSize(string pageSize)
        {
            var seeded = await EnsurePaginationRolesSeededAsync();
            var expectedCount = Math.Min(_baselineRoleCount + CreatedAndSeededRoleCount, int.Parse(pageSize));
            var listRolesPage = new ListRolesPage(Page);
            await listRolesPage.GoToAsync(forceReload: seeded);        
            await listRolesPage.SetPageSizeAsync(pageSize);
            await Expect(listRolesPage.Rows).ToHaveCountAsync(expectedCount);
            await Expect(Page).ToHaveURLAsync(new Regex(".*/roles/list"));
        }

        /// <summary>
        /// Verify that it is possible to search for roles
        /// </summary>
        /// <param name="searchFilter"></param>
        /// <param name="pageSize"></param>
        /// <param name="expectedRowCount"></param>
        /// <returns></returns>
        [Order(60)]
        [TestCase("1", "10", 3)]
        [TestCase("2", "10", 1)]
        [TestCase("role-1", "10", 3)]
        [TestCase("role-2", "10", 1)]
        [TestCase("rol", "20", 11)]
        [TestCase("role", "10", 10)]       
        public async Task Test_That_Can_Search_Roles(string searchFilter, string pageSize, int expectedRowCount)
        {
            var seeded = await EnsurePaginationRolesSeededAsync();
            var listRolesPage = new ListRolesPage(Page);
            await listRolesPage.GoToAsync(forceReload: seeded);          
            await listRolesPage.SetPageSizeAsync(pageSize);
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
        [TestCase("role-1", "IdentityUser")]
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
        [TestCase("role-2", "IdentityUser")]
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
        [TestCase("IdentityUser", "read-write", "applications", true, false)]
        [TestCase("IdentityUser", "read-write", "roles", true, false)]
        [TestCase("IdentityUser", "read-write", "dummy", true, true)]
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
        [TestCase("IdentityUser", "read-write", "dummy")]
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
        [TestCase("IdentityUser", "read-write", "roles", "read-write", "scopes", true, false)]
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
        [TestCase("IdentityUser")]
        [TestCase("role-2")]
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
