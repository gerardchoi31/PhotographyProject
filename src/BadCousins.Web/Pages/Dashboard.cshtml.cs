using BadCousins.Application.Faq;
using BadCousins.Application.Gallery;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BadCousins.Web.Pages;

public sealed class DashboardModel(IGalleryService gallery, IFaqService faq) : PageModel
{
    public IReadOnlyList<GalleryPhotographer> Photographers { get; private set; } = [];

    public FaqAnswers Answers { get; private set; } = new([], null, [], 0, [], []);

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Photographers = await gallery.GetPhotographersAsync(cancellationToken);
        Answers = await faq.GetAnswersAsync(cancellationToken);
    }
}
