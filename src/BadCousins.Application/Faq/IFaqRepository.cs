namespace BadCousins.Application.Faq;

public interface IFaqRepository
{
    /// <summary>Lists photographers in the order they were added, with their event types and prices.</summary>
    Task<IReadOnlyList<FaqPhotographer>> ListPhotographersExceptAsync(
        int photographerId, CancellationToken cancellationToken);
}
