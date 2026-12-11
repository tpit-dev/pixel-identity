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
        private static readonly HashSet<string> TestScopeNames = new(StringComparer.Ordinal)
        {
            "ui-scope-01", "ui-scope-02"
        };

        private readonly string _baseUrl;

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
        }

        [OneTimeTearDown]
        public async Task OneTimeTearDown()
        {
            await CleanupTestScopesAsync();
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
        /// Verify that it is possible to add new scopes
        /// </summary>
        /// <param name="roleName">Name of the scope to add</param>
        /// <returns></returns>
        [Test, Order(30)]
        [TestCase("ui-scope-01", "resource-01", "scope description")]
        [TestCase("ui-scope-02", "resource-02", "scope description")]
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
        [TestCase("ui-scope-01")]      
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
        /// Verify that it is possible to search for scopes
        /// </summary>
        /// <param name="searchFilter"></param>
        /// <param name="expectedRowCount"></param>
        /// <returns></returns>
        [Order(60)]
        [TestCase("ui-scope-01", 1)]
        [TestCase("ui-scope-missing", 0)]
        public async Task Test_That_Can_Search_Scopes(string searchFilter, int expectedRowCount)
        {
            var listScopesPage = new ListScopesPage(Page);
            await listScopesPage.GoToAsync();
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
        [TestCase("ui-scope-01", "UI Scope One", "UI Scope One description")]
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
        [TestCase("ui-scope-01", "resource-02")]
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
        [TestCase("ui-scope-01", "resource-01")]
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
        [TestCase("ui-scope-01", "resource-02")]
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
        [TestCase("ui-scope-01")]
        [TestCase("ui-scope-02")]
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
