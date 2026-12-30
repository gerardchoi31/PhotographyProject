using BadCousins.Application.Booking;
using BadCousins.Application.Faq;
using BadCousins.Application.Gallery;
using Microsoft.Extensions.Options;

namespace BadCousins.Application.Tests.Faq;

public sealed class FaqServiceTests
{
    private readonly FakeFaqRepository _repository = new();
    private readonly FaqService _service;

    public FaqServiceTests() =>
        _service = new FaqService(
            _repository,
            Options.Create(new GalleryOptions { ExcludedPhotographerId = 7 }),
            Options.Create(new BookingOptions { ReservationFee = 1500.50m }));

    [Fact]
    public async Task GetAnswers_excludes_the_configured_photographer()
    {
        await _service.GetAnswersAsync(CancellationToken.None);

        Assert.Equal(7, _repository.ExcludedPhotographerId);
    }

    [Fact]
    public async Task GetAnswers_lists_each_event_type_once_in_the_order_they_were_added()
    {
        _repository.Photographers =
        [
            new("First", null, [new(2, "Wedding", 100m, 2), new(5, "Baptism", 100m, 2)]),
            new("Second", null, [new(1, "Pre-nup", 100m, 2), new(3, " wedding ", 100m, 2), new(4, "Party", null, 2)])
        ];

        var answers = await _service.GetAnswersAsync(CancellationToken.None);

        Assert.Equal(["Pre-nup", "Wedding", "Party", "Baptism"], answers.EventTypes);
    }

    [Fact]
    public async Task GetAnswers_gives_other_apart_from_the_event_types()
    {
        _repository.Photographers =
        [
            new("First", null, [new(1, "Wedding", 100m, 2), new(2, " OTHER ", null, 2), new(3, "Other party", 100m, 2)]),
            new("Second", null, [new(4, "other", 100m, 2)])
        ];

        var answers = await _service.GetAnswersAsync(CancellationToken.None);

        Assert.Equal(["Wedding", "Other party"], answers.EventTypes);
        Assert.Equal("OTHER", answers.OtherEventType);
    }

    [Fact]
    public async Task GetAnswers_gives_no_other_when_no_photographer_offers_it()
    {
        _repository.Photographers = [new("First", null, [new(1, "Wedding", 100m, 2)])];

        var answers = await _service.GetAnswersAsync(CancellationToken.None);

        Assert.Equal(["Wedding"], answers.EventTypes);
        Assert.Null(answers.OtherEventType);
    }

    [Fact]
    public async Task GetAnswers_lists_no_event_types_when_other_is_the_only_one()
    {
        _repository.Photographers = [new("First", null, [new(1, "Other", 100m, 2)])];

        var answers = await _service.GetAnswersAsync(CancellationToken.None);

        Assert.Empty(answers.EventTypes);
        Assert.Equal("Other", answers.OtherEventType);
        Assert.Equal("Other", Assert.Single(answers.Prices).EventType);
    }

    [Fact]
    public async Task GetAnswers_lists_the_price_of_other_last_when_event_types_are_added_after_it()
    {
        _repository.Photographers =
        [
            new("First", null, [new(1, "Wedding", 100m, 2), new(2, "Other", 200m, 2), new(3, "Baptism", 300m, 2)])
        ];

        var answers = await _service.GetAnswersAsync(CancellationToken.None);

        Assert.Equal(["Wedding", "Baptism", "Other"], answers.Prices.Select(row => row.EventType));
        Assert.Equal([200m], GetPrices(answers.Prices[^1]));
    }

    [Fact]
    public async Task GetAnswers_gives_each_photographers_price_for_each_event_type()
    {
        _repository.Photographers =
        [
            new("First", null, [new(1, "Wedding", 30000m, 2), new(2, "Baptism", 1234.50m, 2)]),
            new("Second", null, [new(3, "Baptism", 0m, 2), new(4, " wedding ", 28000m, 2)])
        ];

        var answers = await _service.GetAnswersAsync(CancellationToken.None);

        Assert.Equal(["Wedding", "Baptism"], answers.Prices.Select(row => row.EventType));
        Assert.Equal([30000m, 28000m], GetPrices(answers.Prices[0]));
        Assert.Equal([1234.50m, 0m], GetPrices(answers.Prices[1]));
    }

    [Fact]
    public async Task GetAnswers_gives_each_photographers_own_length_for_each_event_type()
    {
        _repository.Photographers =
        [
            new("First", null, [new(1, "Wedding", 30000m, 8), new(2, "Baptism", 6000m, 1)]),
            new("Second", null, [new(3, " wedding ", 28000m, 5)])
        ];

        var answers = await _service.GetAnswersAsync(CancellationToken.None);

        Assert.Equal([8, 5], GetHours(answers.Prices[0]));
        Assert.Equal([1, null], GetHours(answers.Prices[1]));
    }

    [Fact]
    public async Task GetAnswers_gives_the_length_when_an_event_type_is_offered_without_a_price()
    {
        _repository.Photographers =
        [
            new("First", null, [new(1, "Wedding", null, 3)]),
            new("Second", null, [new(2, "Wedding", 28000m, 5)])
        ];

        var answers = await _service.GetAnswersAsync(CancellationToken.None);

        var row = Assert.Single(answers.Prices);
        Assert.Equal([null, 28000m], GetPrices(row));
        Assert.Equal([3, 5], GetHours(row));
    }

    [Fact]
    public async Task GetAnswers_gives_no_price_when_an_event_type_is_not_offered_or_has_no_rate()
    {
        _repository.Photographers =
        [
            new("First", null, [new(1, "Wedding", 30000m, 2), new(2, "Baptism", null, 2)]),
            new("Second", null, []),
            new("Third", null, [new(3, "Baptism", 6000m, 2)])
        ];

        var answers = await _service.GetAnswersAsync(CancellationToken.None);

        Assert.Equal([30000m, null, null], GetPrices(answers.Prices[0]));
        Assert.Equal([null, null, 6000m], GetPrices(answers.Prices[1]));
    }

    [Fact]
    public async Task GetAnswers_lists_no_prices_when_no_event_type_has_one()
    {
        _repository.Photographers = [new("First", null, [new(1, "Wedding", null, 2)])];

        var answers = await _service.GetAnswersAsync(CancellationToken.None);

        Assert.Equal(["Wedding"], answers.EventTypes);
        Assert.Empty(answers.Prices);
    }

    [Fact]
    public async Task GetAnswers_names_every_photographer_even_when_two_have_the_same_name()
    {
        _repository.Photographers = [new("Same Name", null, []), new("Other", null, []), new("Same Name", null, [])];

        var answers = await _service.GetAnswersAsync(CancellationToken.None);

        Assert.Equal(["Same Name", "Other", "Same Name"], answers.Photographers);
    }

    [Fact]
    public async Task GetAnswers_lists_each_location_once_and_skips_blank_ones()
    {
        _repository.Photographers =
        [
            new("First", "Example City ", []),
            new("Second", null, []),
            new("Third", "   ", []),
            new("Fourth", "Another Town", []),
            new("Fifth", " example city", [])
        ];

        var answers = await _service.GetAnswersAsync(CancellationToken.None);

        Assert.Equal(["Example City", "Another Town"], answers.Locations);
    }

    [Fact]
    public async Task GetAnswers_returns_empty_lists_when_there_are_no_photographers()
    {
        var answers = await _service.GetAnswersAsync(CancellationToken.None);

        Assert.Empty(answers.EventTypes);
        Assert.Null(answers.OtherEventType);
        Assert.Empty(answers.Prices);
        Assert.Empty(answers.Photographers);
        Assert.Empty(answers.Locations);
    }

    [Fact]
    public async Task GetAnswers_gives_the_reservation_fee_from_the_settings_when_there_are_no_photographers()
    {
        var answers = await _service.GetAnswersAsync(CancellationToken.None);

        Assert.Equal(1500.50m, answers.ReservationFee);
    }

    private static IEnumerable<decimal?> GetPrices(FaqPriceRow row) => row.Offers.Select(offer => offer?.Price);

    private static IEnumerable<int?> GetHours(FaqPriceRow row) => row.Offers.Select(offer => offer?.Hours);

    private sealed class FakeFaqRepository : IFaqRepository
    {
        public IReadOnlyList<FaqPhotographer> Photographers { get; set; } = [];
        public int? ExcludedPhotographerId { get; private set; }

        public Task<IReadOnlyList<FaqPhotographer>> ListPhotographersExceptAsync(
            int photographerId, CancellationToken cancellationToken)
        {
            ExcludedPhotographerId = photographerId;
            return Task.FromResult(Photographers);
        }
    }
}
