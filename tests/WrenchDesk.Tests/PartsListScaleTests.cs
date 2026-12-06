using WrenchDesk.Data;

namespace WrenchDesk.Tests;

/// <summary>
/// A shop with a real parts list has hundreds of items. Rendering every one of them as an
/// editable row is what made the settings screen take the best part of a second to open and
/// then lag on every click, so what reaches the screen is bounded now.
/// </summary>
public class PartsListScaleTests
{
    private static List<QuickItem> Parts(int count) =>
        Enumerable.Range(1, count)
            .Select(i => new QuickItem { Id = i, Name = $"Part number {100000 + i}", Code = $"040{i:0000000}" })
            .ToList();

    [Fact]
    public void However_long_the_list_only_a_screenful_is_rendered()
    {
        var thousand = Parts(1000);

        Assert.Equal(25, QuickItemRepo.Matching(thousand, null, 25).Count);
        Assert.Equal(1000, QuickItemRepo.CountMatching(thousand, null));
    }

    [Fact]
    public void A_short_list_is_shown_whole()
    {
        var few = Parts(8);

        Assert.Equal(8, QuickItemRepo.Matching(few, null, 25).Count);
    }

    [Fact]
    public void Searching_reaches_an_item_far_past_the_end_of_the_screen()
    {
        var thousand = Parts(1000);

        // The nine-hundredth item is unreachable by scrolling a capped list; the search is how
        // somebody gets to it.
        var found = QuickItemRepo.Matching(thousand, "100900", 25);

        Assert.Single(found);
        Assert.Equal("Part number 100900", found[0].Name);
    }

    [Fact]
    public void A_scanned_barcode_finds_its_row_here_too()
    {
        var items = new List<QuickItem>
        {
            new() { Name = "Air Filter", Code = "0401234567" },
            new() { Name = "Deck Belt", Code = "0409999999" }
        };

        var found = QuickItemRepo.Matching(items, "0401234567", 25);

        Assert.Single(found);
        Assert.Equal("Air Filter", found[0].Name);
    }

    [Fact]
    public void Searching_does_not_care_about_capitals()
    {
        var items = new List<QuickItem> { new() { Name = "Air Filter" } };

        Assert.Single(QuickItemRepo.Matching(items, "air", 25));
        Assert.Single(QuickItemRepo.Matching(items, "FILTER", 25));
    }

    [Fact]
    public void The_count_is_what_matched_not_what_is_shown()
    {
        var thousand = Parts(1000);

        // So the screen can say "40 of 1000 match, showing 25" rather than quietly hiding them.
        Assert.Equal(1000, QuickItemRepo.CountMatching(thousand, "Part number"));
        Assert.Equal(25, QuickItemRepo.Matching(thousand, "Part number", 25).Count);
    }

    [Fact]
    public void Nothing_matching_shows_nothing_rather_than_everything()
    {
        var items = Parts(50);

        Assert.Empty(QuickItemRepo.Matching(items, "carburettor for a submarine", 25));
        Assert.Equal(0, QuickItemRepo.CountMatching(items, "carburettor for a submarine"));
    }

    [Fact]
    public void An_item_with_no_barcode_does_not_blow_up_the_search()
    {
        var items = new List<QuickItem> { new() { Name = "Air Filter", Code = "" } };

        Assert.Single(QuickItemRepo.Matching(items, "air", 25));
        Assert.Empty(QuickItemRepo.Matching(items, "0401234567", 25));
    }

    [Fact]
    public void Prices_for_the_whole_list_come_back_in_one_query()
    {
        using var h = new TestDb();
        var ticketId = h.NewTicket(h.NewCustomer());

        h.AddLine(ticketId, "Part", 1, 14.99m, taxable: true, description: "Air Filter");
        h.AddLine(ticketId, "Part", 1, 90.00m, taxable: true, description: "Deck Belt");

        // The counter used to ask for each tile's price separately, on every render.
        var prices = h.QuickItems.LastChargedByName();

        Assert.Equal(1499, prices["Air Filter"]);
        Assert.Equal(9000, prices["Deck Belt"]);
    }
}
