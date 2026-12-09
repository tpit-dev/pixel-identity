using System.Threading.Tasks;
using NUnit.Framework;
using Pixel.Identity.UI.Tests.NUnit;

namespace Pixel.Identity.UI.Tests;

[SetUpFixture]
public class PlaywrightAssemblySetup
{
    [OneTimeTearDown]
    public async Task TearDown()
    {
        await PlaywrightBrowserBase.DisposeSharedResourcesAsync().ConfigureAwait(false);
    }
}
