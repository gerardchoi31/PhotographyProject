using BadCousins.Application.Gallery;
using Microsoft.Extensions.DependencyInjection;

namespace BadCousins.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services.AddScoped<IGalleryService, GalleryService>();
}
