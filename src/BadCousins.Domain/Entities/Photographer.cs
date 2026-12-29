namespace BadCousins.Domain.Entities;

public sealed class Photographer
{
    public int Id { get; init; }
    public required string FirstName { get; init; }
    public required string LastName { get; init; }
    public required string Email { get; init; }
    public string? Phone { get; init; }
    public string? FacebookAccount { get; init; }
    public string? Location { get; init; }
    public string? PasswordHash { get; init; }
    public bool MustChangePassword { get; init; }
}
