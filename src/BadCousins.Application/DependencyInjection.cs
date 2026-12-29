using BadCousins.Application.Accounts;
using BadCousins.Application.Booking;
using BadCousins.Application.Faq;
using BadCousins.Application.Gallery;
using Microsoft.Extensions.DependencyInjection;

namespace BadCousins.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services
            .AddSingleton(TimeProvider.System)
            .AddScoped<IAccountService, AccountService>()
            .AddScoped<IBookingCalendarService, BookingCalendarService>()
            .AddScoped<IBookingTimeService, BookingTimeService>()
            .AddScoped<IBookingAvailabilityService, BookingAvailabilityService>()
            .AddScoped<BookingCatalog>()
            .AddScoped<BookingRequestChecker>()
            .AddScoped<NewBookingNotifier>()
            .AddScoped<IBookingService, BookingService>()
            .AddScoped<IPhotographerBookingService, PhotographerBookingService>()
            .AddScoped<IFaqService, FaqService>()
            .AddScoped<IGalleryService, GalleryService>();
}
