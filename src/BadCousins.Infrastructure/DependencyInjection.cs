using BadCousins.Application.Accounts;
using BadCousins.Application.Booking;
using BadCousins.Application.Emails;
using BadCousins.Application.Faq;
using BadCousins.Application.Gallery;
using BadCousins.Infrastructure.Emails;
using BadCousins.Infrastructure.Persistence;
using BadCousins.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BadCousins.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<PhotographyDbContext>(options =>
            options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

        return services
            .AddSingleton<IPasswordHasher, PasswordHasher>()
            .AddSingleton<IEmailSender, SmtpEmailSender>()
            .AddScoped<IAccountRepository, AccountRepository>()
            .AddScoped<IBookingRepository, BookingRepository>()
            .AddScoped<IFaqRepository, FaqRepository>()
            .AddScoped<IPaymentCodeRepository, PaymentCodeRepository>()
            .AddScoped<IPhotographerBookingRepository, PhotographerBookingRepository>()
            .AddScoped<IPhotographerContactRepository, PhotographerContactRepository>()
            .AddScoped<IPictureRepository, PictureRepository>();
    }
}
