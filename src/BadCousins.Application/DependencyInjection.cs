using BadCousins.Application.Booking;
using BadCousins.Application.Gallery;
using Microsoft.Extensions.DependencyInjection;

namespace BadCousins.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services
            .AddSingleton(TimeProvider.System)
            .AddScoped<IBookingCalendarService, BookingCalendarService>()
            .AddScoped<IBookingTimeService, BookingTimeService>()
            .AddScoped<IBookingService, BookingService>()
            .AddScoped<IGalleryService, GalleryService>();
}
