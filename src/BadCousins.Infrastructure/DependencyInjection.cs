using BadCousins.Application.Booking;
using BadCousins.Application.Gallery;
using BadCousins.Infrastructure.Persistence;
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
            .AddScoped<IBookingRepository, BookingRepository>()
            .AddScoped<IPictureRepository, PictureRepository>();
    }
}
