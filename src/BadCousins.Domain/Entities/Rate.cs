namespace BadCousins.Domain.Entities;

public sealed class Rate
{
    public int Id { get; init; }
    public int PhotographerId { get; init; }
    public int EventTypeId { get; init; }
    public decimal Price { get; init; }
}
