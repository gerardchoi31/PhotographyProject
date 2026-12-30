namespace BadCousins.Domain.Entities;

public sealed class EventType
{
    public int Id { get; init; }
    public int PhotographerId { get; init; }
    public required string Name { get; init; }
    public int Hours { get; init; }
    public Rate? Rate { get; init; }
}
