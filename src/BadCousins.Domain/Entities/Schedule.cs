namespace BadCousins.Domain.Entities;

public sealed class Schedule
{
    public int Id { get; init; }
    public int CustomerId { get; init; }
    public int PhotographerId { get; init; }
    public DateOnly Date { get; init; }
    public TimeOnly StartTime { get; init; }
    public TimeOnly EndTime { get; init; }
    public DateTime? CancelledAt { get; init; }
    public DateTime? ApprovedAt { get; init; }
    public decimal? Price { get; init; }
    public Customer? Customer { get; init; }
}
