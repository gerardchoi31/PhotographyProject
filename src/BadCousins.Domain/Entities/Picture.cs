namespace BadCousins.Domain.Entities;

public sealed class Picture
{
    public int Id { get; init; }
    public int PhotographerId { get; init; }
    public string? Title { get; init; }
    public byte[]? ImageData { get; init; }
    public Photographer? Photographer { get; init; }
}
