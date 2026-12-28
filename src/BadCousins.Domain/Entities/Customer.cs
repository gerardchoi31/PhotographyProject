namespace BadCousins.Domain.Entities;

public sealed class Customer
{
    public int Id { get; init; }
    public int PhotographerId { get; init; }
    public required string FirstName { get; init; }
    public required string LastName { get; init; }
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public string? EventType { get; init; }
}
