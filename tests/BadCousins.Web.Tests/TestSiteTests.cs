using BadCousins.Application.Emails;
using BadCousins.Web.Tests.Fakes;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace BadCousins.Web.Tests;

/// <summary>Checks that the tests cannot reach the real database, mail server or encryption keys.</summary>
public sealed class TestSiteTests : IDisposable
{
    private readonly TestSite _site = new();

    public void Dispose() => _site.Dispose();

    [Fact]
    public void Site_uses_none_of_the_developers_settings()
    {
        var settings = _site.Services.GetRequiredService<IConfiguration>();

        Assert.Equal(
            TestSite.EnvironmentName, _site.Services.GetRequiredService<IHostEnvironment>().EnvironmentName);
        Assert.DoesNotContain(
            ((IConfigurationRoot)settings).Providers.OfType<JsonConfigurationProvider>(),
            file => file.Source.Path is "secrets.json" or "appsettings.Development.json");
        Assert.Equal(TestSite.ConnectionString, settings.GetConnectionString("PhotographyProject"));
        Assert.True(_site.Services.GetRequiredService<IOptions<EmailOptions>>().Value.IsEmpty);
    }

    [Fact]
    public void Site_sends_emails_and_keeps_keys_only_in_memory()
    {
        Assert.Same(_site.Emails, _site.Services.GetRequiredService<IEmailSender>());
        Assert.IsType<InMemoryKeyRepository>(
            _site.Services.GetRequiredService<IOptions<KeyManagementOptions>>().Value.XmlRepository);
    }
}
