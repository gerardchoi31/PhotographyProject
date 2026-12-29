using System.Reflection;
using BadCousins.Application.Accounts;
using BadCousins.Application.Booking;
using BadCousins.Application.Emails;
using BadCousins.Application.Faq;
using BadCousins.Application.Gallery;
using BadCousins.Web.Links;
using BadCousins.Web.Tests.Fakes;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BadCousins.Web.Tests;

/// <summary>
/// The real site, run in memory with fakes in place of the database and the mail server. Each test starts its own,
/// so no test sees another's changes or uses up its sign-in attempts.
/// </summary>
internal sealed class TestSite : WebApplicationFactory<Program>
{
    /// <summary>Not Development, which would load the developer's connection string and user secrets.</summary>
    public const string EnvironmentName = "Testing";

    /// <summary>SQL Server's client refuses this text before it connects to anything.</summary>
    public const string ConnectionString = "the tests have no database";

    private static readonly Assembly _infrastructure = typeof(Infrastructure.DependencyInjection).Assembly;

    public FakeBookingRepository NewBookings { get; } = new();

    public FakePhotographerBookingRepository Bookings { get; } = new();

    public FakeFaqRepository Faq { get; } = new();

    public FakePictureRepository Pictures { get; } = new();

    public FakeEmailSender Emails { get; } = new();

    public LinkTokens Links => Services.GetRequiredService<LinkTokens>();

    /// <summary>The site starts and answers in the test's current culture, as if it were the server's.</summary>
    public Visitor CreateVisitor(string? acceptLanguage = null)
    {
        Server.PreserveExecutionContext = true;
        var client = CreateClient(new() { AllowAutoRedirect = false });

        if (acceptLanguage is not null)
        {
            client.DefaultRequestHeaders.AcceptLanguage.ParseAdd(acceptLanguage);
        }

        return new(client);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // These win over the settings files and the computer's environment variables.
        builder.UseEnvironment(EnvironmentName);
        builder.UseSetting("ConnectionStrings:PhotographyProject", ConnectionString);
        builder.UseSetting("Gallery:ExcludedPhotographerId", $"{FakePhotographer.Excluded.Id}");
        builder.UseSetting("Booking:ReservationFee", "1500");
        builder.UseSetting("Email:Host", "");
        builder.UseSetting("Email:UserName", "");
        builder.UseSetting("Email:Password", "");
        builder.UseSetting("Email:FromAddress", "");

        // The default providers include the Windows event log.
        builder.ConfigureLogging(logging => logging.ClearProviders().AddConsole());

        // With Infrastructure's services removed, the site does not start if one has no fake here.
        builder.UseDefaultServiceProvider(options => options.ValidateOnBuild = options.ValidateScopes = true);
        builder.ConfigureTestServices(ReplaceInfrastructure);
    }

    private void ReplaceInfrastructure(IServiceCollection services)
    {
        foreach (var service in services.Where(IsFromInfrastructure).ToList())
        {
            services.Remove(service);
        }

        services
            .AddSingleton<TimeProvider, FakeTimeProvider>()
            .AddSingleton<IEmailSender>(Emails)
            .AddSingleton<IAccountRepository, FakeAccountRepository>()
            .AddSingleton<IBookingRepository>(NewBookings)
            .AddSingleton<IFaqRepository>(Faq)
            .AddSingleton<IPaymentCodeRepository, FakePaymentCodeRepository>()
            .AddSingleton<IPhotographerBookingRepository>(Bookings)
            .AddSingleton<IPhotographerContactRepository, FakePhotographerContactRepository>()
            .AddSingleton<IPictureRepository>(Pictures)
            .Configure<KeyManagementOptions>(options => options.XmlRepository = new InMemoryKeyRepository());
    }

    // The password hasher only calculates, so the real one stays.
    private static bool IsFromInfrastructure(ServiceDescriptor service) =>
        service.ServiceType != typeof(IPasswordHasher)
        && (service.ServiceType.Assembly == _infrastructure || service.ImplementationType?.Assembly == _infrastructure);
}
