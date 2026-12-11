using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NUnit.Framework;
using Pixel.Identity.UI.Tests.ComponentModels;
using Pixel.Identity.UI.Tests.Helpers;
using Pixel.Identity.UI.Tests.NUnit;
using Pixel.Identity.UI.Tests.PageModels.Scopes;

namespace Pixel.Identity.UI.Tests
{
    [TestFixture, Order(50)]
    internal class ScopesFixture : PageSessionTest
    {
        private static readonly (string Name, string Resource, string Description)[] SeededPaginationScopes =
        [
            ("scope-03", "resource-03", "scope description"),
            ("scope-04", "resource-04", "scope description"),
            ("scope-05", "resource-05", "scope description"),
            ("scope-06", "resource-06", "scope description"),
            ("scope-07", "resource-07", "scope description"),
            ("scope-08", "resource-08", "scope description"),
            ("scope-09", "resource-09", "scope description"),
            ("scope-10", "resource-10", "scope description")
        ];

        private static readonly HashSet<string> TestScopeNames = new(StringComparer.Ordinal)
        {
            "scope-01", "scope-02", "scope-03", "scope-04", "scope-05",
            "scope-06", "scope-07", "scope-08", "scope-09", "scope-10"
        };

        private readonly string _baseUrl;
        private bool _paginationScopesSeeded;
        private int _baselineScopeCount;
        private const int CreatedAndSeededScopeCount = 10;

        public ScopesFixture()
        {
            _baseUrl = ConfigurationFactory.Create()["BaseUrl"];
        }


        [OneTimeSetUp]
        public async Task OneTimeSetup()
        {
            // Session cookies come from the shared storage state, so no login is needed here
            await Page.GotoAsync(_baseUrl);
            await Expect(Page.Locator("#signedInMenu")).ToBeVisibleAsync(new() { Timeout = 15_000 });
            await CleanupTestScopesAsync();
            _baselineScopeCount = await GetScopeTotalCountAsync();
        }

        private async Task<int> GetScopeTotalCountAsync()
        {
            var api = await CreateAdminApiContextAsync(Page);
            try
            {
                return await TestDataManager.GetTotalCountAsync(api, _baseUrl, "api/scopes");
            }
            finally
            {
                await api.DisposeAsync();
            }
        }

        [OneTimeTearDown]
        public async Task OneTimeTearDown()
        {
            await CleanupTestScopesAsync();
        }

        private async Task<bool> EnsurePaginationScopesSeededAsync()
        {
            if (_paginationScopesSeeded)
            {
                return false;
            }

            await SeedPaginationScopesAsync();
            _paginationScopesSeeded = true;
            return true;
        }

        private async Task SeedPaginationScopesAsync()
        {
            var api = await CreateAdminApiContextAsync(Page);
            try
            {
                await TestDataManager.SeedScopesAsync(api, _baseUrl, SeededPaginationScopes);
            }
            finally
            {
                await api.DisposeAsync();
            }
        }

        private async Task CleanupTestScopesAsync()
        {
            var api = await CreateAdminApiContextAsync(Page);
            try
            {
                await TestDataManager.DeleteScopesAsync(api, _baseUrl, TestScopeNames);
            }
            finally
            {
                await api.DisposeAsync();
            }
        }

        /// <summary>
        /// Verify that it is possible to open add scope page by clicking on + icon on list scopes page
        /// </summary>
        /// <returns></returns>
        [Test, Order(10)]
        public async Task Test_That_Can_Open_AddNew_Scope_Page()
        {
            var listScopesPage = new ListScopesPage(Page);
            await listScopesPage.GoToAsync();
            await listScopesPage.AddNew();
            await Expect(Page).ToHaveURLAsync(new Regex(".*/scopes/new"));
        }

        /// <summary>
        /// Verify that it is not possible to navigate to next page when table doesn't have
        /// enough rows.
        /// </summary>
        /// <returns></returns>
        [Test, Order(15)]
        public async Task Test_That_Can_Not_NavigateToNext_When_Only_Single_Page_Available()
        {
            Assume.That(_baselineScopeCount, Is.LessThanOrEqualTo(10), "Store already has more than one page of scopes.");
            var listScopesPage = new ListScopesPage(Page);
            await listScopesPage.GoToAsync();
            await Expect(listScopesPage.Rows).ToHaveCountAsync(_baselineScopeCount);
            await Expect(listScopesPage.NextPageButton).ToBeDisabledAsync();
            await Expect(Page).ToHaveURLAsync(new Regex(".*/scopes/list"));
        }

        /// <summary>
        /// Verify that it is not possible to navigate to previous page when current page is first page
        /// </summary>
        /// <returns></returns>
        [Test, Order(20)]
        public async Task Test_That_Can_Not_NavigateToPrevious_When_Currently_On_First_Page()
        {
            var listScopesPage = new ListScopesPage(Page);
            await listScopesPage.GoToAsync();
            await Expect(listScopesPage.PreviousPageButton).ToBeDisabledAsync();
            await Expect(Page).ToHaveURLAsync(new Regex(".*/scopes/list"));
        }

        /// <summary>
        /// Verify that it is possible to add new scopes
        /// </summary>
        /// <param name="roleName">Name of the scope to add</param>
        /// <returns></returns>
        [Test, Order(30)]
        [TestCase("scope-01", "resource-01", "scope description")]
        [TestCase("scope-02", "resource-02", "scope description")]
        public async Task Test_That_Can_Create_New_Scopes(string scopeName, string resource, string description)
        {
            var listScopesPage = new ListScopesPage(Page);
            await listScopesPage.GoToAsync();
            var addScopesPage = new AddScopePage(Page);
            await addScopesPage.GoToAsync();
            await addScopesPage.CreateScope(scopeName, description, resource);
            await Expect(Page).ToHaveURLAsync(new Regex(".*/scopes/list"));
        }

        /// <summary>
        /// Verify that it is not possible to add a duplicate scope
        /// </summary>
        /// <param name="scopeName">Duplicate scope name</param>
        /// <returns></returns>
        [Order(35)]
        [TestCase("scope-01")]      
        public async Task Test_That_Can_Not_Create_Duplicate_Scope(string scopeName)
        {
            var listScopesPage = new ListScopesPage(Page);
            await listScopesPage.GoToAsync();
            var addScoesPage = new AddScopePage(Page);
            await addScoesPage.GoToAsync();
            await Page.FillAsync("#inputScopeName", scopeName);
            await Page.FillAsync("#inputDisplayName", scopeName);
            await Page.ClickAsync("#btnAddScope");
            await new DialogComponent(Page).ExpectErrorContainingAsync($"A scope already exists with name {scopeName}");
            await Expect(Page).ToHaveURLAsync(new Regex(".*/scopes/new"));
        }

        /// <summary>
        /// Verify that it is possible to navigate to next page when there is more than 1 page available
        /// </summary>
        /// <returns></returns>
        [Test, Order(40)]
        public async Task Test_That_Can_NavigateToNext_When_Multiple_Pages_Are_Available()
        {
            var seeded = await EnsurePaginationScopesSeededAsync();
            var expectedSecondPageCount = Math.Min(_baselineScopeCount + CreatedAndSeededScopeCount - 10, 10);
            var listScopesPage = new ListScopesPage(Page);
            await listScopesPage.GoToAsync(forceReload: seeded);
            await Expect(listScopesPage.Rows).ToHaveCountAsync(10);
            await Expect(listScopesPage.NextPageButton).ToBeEnabledAsync();
            await listScopesPage.NavigateToNextAsync();
            await Expect(listScopesPage.Rows).ToHaveCountAsync(expectedSecondPageCount);
            await Expect(Page).ToHaveURLAsync(new Regex(".*/scopes/list"));
        }

        /// <summary>
        /// Verify that it is possible to navigate to previous page when current page is not first page
        /// </summary>
        /// <returns></returns>
        [Test, Order(45)]
        public async Task Test_That_Can_NavigateToPrevious_If_Not_On_First_Page()
        {
            var seeded = await EnsurePaginationScopesSeededAsync();
            var expectedSecondPageCount = Math.Min(_baselineScopeCount + CreatedAndSeededScopeCount - 10, 10);
            var listScopesPage = new ListScopesPage(Page);
            await listScopesPage.GoToAsync(forceReload: seeded);
            await listScopesPage.NavigateToNextAsync();
            await Expect(listScopesPage.Rows).ToHaveCountAsync(expectedSecondPageCount);
            await Expect(listScopesPage.PreviousPageButton).ToBeEnabledAsync();
            await listScopesPage.NavigateToPreviousAsync();
            await Expect(listScopesPage.Rows).ToHaveCountAsync(10);
            await Expect(Page).ToHaveURLAsync(new Regex(".*/scopes/list"));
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
            var seeded = await EnsurePaginationScopesSeededAsync();
            var expectedCount = Math.Min(_baselineScopeCount + CreatedAndSeededScopeCount, int.Parse(pageSize));
            var listScopesPage = new ListScopesPage(Page);
            await listScopesPage.GoToAsync(forceReload: seeded);
            await listScopesPage.SetPageSizeAsync(pageSize);
            await Expect(listScopesPage.Rows).ToHaveCountAsync(expectedCount);
            await Expect(Page).ToHaveURLAsync(new Regex(".*/scopes/list"));
        }

        /// <summary>
        /// Verify that it is possible to search for scopes
        /// </summary>
        /// <param name="searchFilter"></param>
        /// <param name="pageSize"></param>
        /// <param name="expectedRowCount"></param>
        /// <returns></returns>
        [Order(60)]
        [TestCase("1", "10", 2)]
        [TestCase("2", "10", 1)]
        [TestCase("scope", "20", 10)]
        [TestCase("scope-1", "10", 1)]
        [TestCase("scope", "10", 10)]       
        public async Task Test_That_Can_Search_Scopes(string searchFilter, string pageSize, int expectedRowCount)
        {
            var seeded = await EnsurePaginationScopesSeededAsync();
            var listScopesPage = new ListScopesPage(Page);
            await listScopesPage.GoToAsync(forceReload: seeded);
            await listScopesPage.SetPageSizeAsync(pageSize);
            await listScopesPage.SearchAsync(searchFilter);
            await Expect(listScopesPage.Rows).ToHaveCountAsync(expectedRowCount);
            await Expect(Page).ToHaveURLAsync(new Regex(".*/scopes/list"));
        }

        /// <summary>
        /// Verify that it is possible to update scope details
        /// </summary>
        /// <param name="existingName"></param>
        /// <param name="newName"></param>
        /// <returns></returns>
        [Order(70)]
        [TestCase("scope-01", "Scope One", "Scope One description")]
        public async Task Test_That_Can_Update_DisplayName_And_Description(string scopeName, string newDisplayName, string newDescription)
        {
            var listScopesPage = new ListScopesPage(Page);
            await listScopesPage.GoToAsync();
            await listScopesPage.EditAsync(scopeName);
            var editScopePage = new EditScopePage(Page);
            var result = await editScopePage.UpdateAsync(newDisplayName, newDescription);
            Assert.That(result, Is.True);
            await listScopesPage.GoToAsync();
            await listScopesPage.SearchAsync(newDisplayName);
            await Expect(listScopesPage.Rows).ToHaveCountAsync(1);
        }

        /// <summary>
        /// Verify that it is possible to add a new resource to scope
        /// </summary>
        /// <param name="scopeName"></param>
        /// <param name="resourceToAdd"></param>
        /// <returns></returns>
        [Order(80)]
        [TestCase("scope-01", "resource-02")]
        public async Task Test_That_Can_Add_Resource_On_Existing_Scope(string scopeName, string resourceToAdd)
        {
            var listScopesPage = new ListScopesPage(Page);
            await listScopesPage.GoToAsync();
            await listScopesPage.EditAsync(scopeName);
            var editScopePage = new EditScopePage(Page);
            var result = await editScopePage.AddResourceAsync(resourceToAdd);
            Assert.That(result, Is.True);          
        }

        /// <summary>
        /// Verify that it is not possible to add a duplicate resource to a scope
        /// </summary>
        /// <param name="scopeName"></param>
        /// <param name="resourceToAdd"></param>
        /// <returns></returns>
        [Order(90)]
        [TestCase("scope-01", "resource-01")]
        public async Task Test_That_Can_Not_Add_Duplicate_Resource_On_Existing_Scope(string scopeName, string resourceToAdd)
        {
            var listScopesPage = new ListScopesPage(Page);
            await listScopesPage.GoToAsync();
            await listScopesPage.EditAsync(scopeName);
            await Page.ClickAsync("#btnAddResources");
            await Page.FillAsync("#inputResourceName", resourceToAdd);
            await Page.ClickAsync("#btnAddResource");
            await Expect(Page.Locator("div#errorAlert")).ToBeVisibleAsync();
            await Page.Locator("div[role='dialog'] .mud-dialog-title button").ClickAsync();
        }


        /// <summary>
        /// Verify that it is possible to delete resource from scope
        /// </summary>
        /// <param name="scopeName"></param>
        /// <param name="resourceToDelete"></param>       
        /// <returns></returns>
        [Order(100)]
        [TestCase("scope-01", "resource-02")]
        public async Task Test_That_Can_Delete_Resource_From_Scope(string scopeName, string resourceToDelete)
        {
            var listScopesPage = new ListScopesPage(Page);
            await listScopesPage.GoToAsync();
            var canEdit = await listScopesPage.EditAsync(scopeName);
            Assert.That(canEdit, Is.True);
            var editScopePage = new EditScopePage(Page);
            var deleted = await editScopePage.DeleteResourceAsync(resourceToDelete);
            Assert.That(deleted, Is.True);
            await listScopesPage.GoToAsync();
            canEdit = await listScopesPage.EditAsync(scopeName);
            Assert.That(canEdit, Is.True);
            var exists = await editScopePage.CheckIfResourceExists(resourceToDelete);
            Assert.That(exists, Is.False);
        }

        /// <summary>
        /// Verify that it is possible to delete existing scopes
        /// </summary>
        /// <param name="scope"></param>
        /// <returns></returns>
        [Order(120)]
        [TestCase("scope-01")]
        [TestCase("scope-02")]
        public async Task Test_That_Can_Delete_Scopes(string scope)
        {
            var listScopesPage = new ListScopesPage(Page);
            await listScopesPage.GoToAsync();
            await listScopesPage.SetPageSizeAsync("10");
            var deleted = await listScopesPage.DeleteAsync(scope);
            Assert.That(deleted, Is.True);
            await listScopesPage.SearchAsync(string.Empty);
            await listScopesPage.SearchAsync(scope);
            await Expect(listScopesPage.Rows).ToHaveCountAsync(0);
            await Expect(Page).ToHaveURLAsync(new Regex(".*/scopes/list"));
        }

    }
}
