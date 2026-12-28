using BadCousins.Application.Gallery;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BadCousins.Web.Pages;

public sealed class DashboardModel(IGalleryService gallery) : PageModel
{
    public IReadOnlyList<GalleryPhotographer> Photographers { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken) =>
        Photographers = await gallery.GetPhotographersAsync(cancellationToken);
}
