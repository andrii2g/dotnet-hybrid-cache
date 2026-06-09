using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;

namespace CentralizedHybridCache.DemoApi.Tests;

public sealed class DemoApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseContentRoot(GetDemoContentRoot());
        builder.ConfigureLogging(logging => logging.ClearProviders());
    }

    private static string GetDemoContentRoot()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        return Path.Combine(root, "demo", "CentralizedHybridCache.DemoApi");
    }
}
