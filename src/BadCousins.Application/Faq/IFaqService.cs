namespace BadCousins.Application.Faq;

public interface IFaqService
{
    /// <summary>Answers from every photographer a visitor can book.</summary>
    Task<FaqAnswers> GetAnswersAsync(CancellationToken cancellationToken);
}
