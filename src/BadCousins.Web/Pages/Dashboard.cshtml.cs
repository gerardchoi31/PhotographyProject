using BadCousins.Application.Gallery;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BadCousins.Web.Pages;

public sealed class DashboardModel(IGalleryService gallery) : PageModel
{
    public IReadOnlyList<GalleryPicture> Pictures { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken) =>
        Pictures = await gallery.GetPicturesAsync(cancellationToken);
}
