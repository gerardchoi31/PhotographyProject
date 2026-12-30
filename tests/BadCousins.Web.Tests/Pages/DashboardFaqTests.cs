using System.Text.RegularExpressions;

namespace BadCousins.Web.Tests.Pages;

public sealed partial class DashboardFaqTests : IDisposable
{
    private const string NoPrice = "<span class=\"visually-hidden\">No price listed</span>";
    private const string NotOffered = $"<td>{NoPrice}</td>";
    private const string FeeQuestion = "Is there a reservation fee?";
    private const string Booking =
        "<p>Choose Book now under a photographer, pick an event type, a date and a start time, "
        + "then enter your details.</p>";

    private const string OtherEvent = "<p>For any other event, choose Other when you book.</p>";

    private readonly TestSite _site = new();
    private readonly Visitor _visitor;

    public DashboardFaqTests() => _visitor = _site.CreateVisitor();

    public void Dispose() => _site.Dispose();

    [Fact]
    public async Task Questions_come_last_on_the_page_and_start_closed()
    {
        var page = await _visitor.GetPageAsync("/");

        Assert.Equal(
            ["About us", "Our photographers", "FAQ"],
            HeadingPattern().Matches(page).Select(match => match.Groups[1].Value));
        Assert.Equal(
            [
                "What events do you photograph?", "How much does a shoot cost?", FeeQuestion,
                "Who are your photographers?", "Where are you based?", "How do I book?"
            ],
            GetQuestions(page));
        Assert.DoesNotContain("<details open", page);
    }

    [Fact]
    public async Task Answers_come_from_every_photographer_except_the_excluded_one()
    {
        var section = GetSection(await _visitor.GetPageAsync("/"));

        Assert.Contains($"<p>Wedding and Baptism.</p>{OtherEvent}", WithoutIndents(section));
        Assert.Contains("<p>Second Tester, Third Tester and Fourth Tester.</p>", section);
        Assert.Contains("<p>Example City.</p>", section);
        Assert.Contains(Booking, section);
        Assert.DoesNotContain("First Tester", section);
    }

    [Fact]
    public async Task Other_is_not_mentioned_when_no_photographer_offers_it()
    {
        _site.Faq.Photographers = [new("Second Tester", null, [new(1, "Wedding", 100m, 2)])];

        var section = GetSection(await _visitor.GetPageAsync("/"));

        Assert.Contains("<p>Wedding.</p>", section);
        Assert.DoesNotContain("For any other event", section);
    }

    [Fact]
    public async Task Only_other_is_mentioned_when_it_is_the_only_event_type()
    {
        _site.Faq.Photographers = [new("Second Tester", null, [new(1, "Other", null, 2)])];

        var section = WithoutIndents(GetSection(await _visitor.GetPageAsync("/")));

        Assert.Contains($"<summary>What events do you photograph?</summary>{OtherEvent}</details>", section);
    }

    [Fact]
    public async Task Events_are_not_asked_about_when_no_event_types_are_stored()
    {
        _site.Faq.Photographers = [new("Second Tester", null, [])];

        Assert.Equal(
            [FeeQuestion, "Who are your photographers?", "How do I book?"],
            GetQuestions(await _visitor.GetPageAsync("/")));
    }

    [Fact]
    public async Task Other_is_the_last_row_of_the_price_table()
    {
        _site.Faq.Photographers = [new("Second Tester", null, [new(1, "Other", 100m, 2), new(2, "Wedding", 200m, 1)])];

        Assert.Contains(
            $"<tr><th scope=\"row\">Wedding</th><td><span>₱200</span>{Length("1 hour")}</td></tr>"
            + $"<tr><th scope=\"row\">Other</th><td><span>₱100</span>{Length("2 hours")}</td></tr></tbody>",
            WithoutIndents(GetSection(await _visitor.GetPageAsync("/"))));
    }

    [Fact]
    public async Task Two_names_are_joined_without_a_comma()
    {
        _site.Faq.Photographers = [new("One Tester", null, []), new("Two Tester", null, [])];

        Assert.Contains("<p>One Tester and Two Tester.</p>", await _visitor.GetPageAsync("/"));
    }

    [Fact]
    public async Task Prices_are_in_a_table_with_a_header_for_each_photographer_and_event_type()
    {
        var table = WithoutIndents(GetSection(await _visitor.GetPageAsync("/")));

        Assert.Contains(
            "<tr><th scope=\"col\">Event type</th><th scope=\"col\">Second Tester</th>"
            + "<th scope=\"col\">Third Tester</th><th scope=\"col\">Fourth Tester</th></tr>",
            table);
        Assert.Contains(
            $"<tr><th scope=\"row\">Wedding</th><td><span>₱30,000</span>{Length("2 hours")}</td>"
            + $"<td><span>₱28,000</span>{Length("1 hour")}</td>{NotOffered}</tr>",
            table);
        Assert.Contains(
            $"<tr><th scope=\"row\">Baptism</th><td><span>₱1,234.50</span>{Length("3 hours")}</td>"
            + $"{NotOffered}{NotOffered}</tr>",
            table);
    }

    [Fact]
    public async Task Length_is_shown_when_an_event_type_is_offered_without_a_price()
    {
        Assert.Contains(
            $"<tr><th scope=\"row\">Other</th><td>{NoPrice}{Length("12 hours")}</td>{NotOffered}{NotOffered}</tr>",
            WithoutIndents(GetSection(await _visitor.GetPageAsync("/"))));
    }

    [Fact]
    public async Task Reservation_fee_comes_from_the_settings()
    {
        Assert.Contains(
            $"<summary>{FeeQuestion}</summary><p>Yes, ₱1,500.</p></details>",
            WithoutIndents(GetSection(await _visitor.GetPageAsync("/"))));
    }

    [Fact]
    public async Task Price_table_can_be_scrolled_with_the_keyboard_and_has_a_name()
    {
        var page = await _visitor.GetPageAsync("/");

        Assert.Contains("role=\"region\" aria-labelledby=\"faq-prices-caption\" tabindex=\"0\"", page);
        Assert.Contains("<caption id=\"faq-prices-caption\"", page);
        Assert.Contains(">Price and length of each event type by photographer</caption>", page);
    }

    [Fact]
    public async Task Only_the_fee_and_booking_questions_are_asked_when_there_are_no_photographers()
    {
        _site.Faq.Photographers = [];

        var page = await _visitor.GetPageAsync("/");

        Assert.Equal([FeeQuestion, "How do I book?"], GetQuestions(page));
        Assert.DoesNotContain("<table", page);
    }

    [Fact]
    public async Task Prices_and_locations_are_not_asked_about_when_none_are_stored()
    {
        _site.Faq.Photographers = [new("Second Tester", " ", [new(1, "Wedding", null, 2)])];

        Assert.Equal(
            ["What events do you photograph?", FeeQuestion, "Who are your photographers?", "How do I book?"],
            GetQuestions(await _visitor.GetPageAsync("/")));
    }

    [Fact]
    public async Task Answers_are_encoded_when_they_hold_html()
    {
        _site.Faq.Photographers = [new("<b>Name</b>", "<i>City</i>", [new(1, "<u>Event</u>", 5m, 2)])];

        // Read as it was sent, because GetPageAsync undoes the encoding.
        var section = GetSection(await (await _visitor.GetAsync("/")).Content.ReadAsStringAsync());

        Assert.Contains("<p>&lt;b&gt;Name&lt;/b&gt;.</p>", section);
        Assert.Contains("<th scope=\"col\">&lt;b&gt;Name&lt;/b&gt;</th>", section);
        Assert.Contains("<p>&lt;i&gt;City&lt;/i&gt;.</p>", section);
        Assert.Contains("<p>&lt;u&gt;Event&lt;/u&gt;.</p>", section);
        Assert.Contains("<th scope=\"row\">&lt;u&gt;Event&lt;/u&gt;</th>", section);
    }

    private static string Length(string words) => $"<span class=\"faq-length\">{words}</span>";

    private static string GetSection(string page) => page.Split("<section class=\"faq\"")[1].Split("</section>")[0];

    private static IReadOnlyList<string> GetQuestions(string page) =>
        QuestionPattern().Matches(GetSection(page)).Select(match => match.Groups[1].Value).ToList();

    private static string WithoutIndents(string html) => IndentPattern().Replace(html, "");

    [GeneratedRegex("<h2[^>]*>([^<]*)</h2>")]
    private static partial Regex HeadingPattern();

    [GeneratedRegex("<summary>([^<]*)</summary>")]
    private static partial Regex QuestionPattern();

    [GeneratedRegex(@"\s*\n\s*")]
    private static partial Regex IndentPattern();
}
