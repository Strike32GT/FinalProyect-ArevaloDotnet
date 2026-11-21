using Riku.Domain.Catalog;

namespace Riku.UnitTests.Catalog;

public sealed class MuseumTests
{
    private static Museum CreateMuseum(string name = "Museo de Arte de Lima") => Museum.Create(
        new MuseumDetails(name, null, MuseumType.National, "Descripción", "Paseo Colón 125", "Cercado de Lima", "Lima", -12.06m, -77.03m),
        DateTime.UtcNow);

    [Theory]
    [InlineData("Museo de Arte de Lima", "museo-de-arte-de-lima")]
    [InlineData("  Museo Nacional de la Cultura Peruana ", "museo-nacional-de-la-cultura-peruana")]
    [InlineData("MATE — Museo Mario Testino", "mate-museo-mario-testino")]
    [InlineData("Lurín & Pachacámac!", "lurin-pachacamac")]
    public void Slug_is_lowercase_ascii_without_accents(string name, string expected)
    {
        Assert.Equal(expected, Museum.CreateSlug(name));
    }

    [Fact]
    public void First_image_becomes_cover_and_new_cover_replaces_previous()
    {
        var museum = CreateMuseum();

        var first = museum.AddImage("https://example.com/1.jpg", "Fachada", isCover: false);
        var second = museum.AddImage("https://example.com/2.jpg", "Sala", isCover: true);

        Assert.False(first.IsCover);
        Assert.True(second.IsCover);
        Assert.Equal(2, second.DisplayOrder);
    }

    [Fact]
    public void Removing_cover_promotes_the_next_image()
    {
        var museum = CreateMuseum();
        var cover = museum.AddImage("https://example.com/1.jpg", "Fachada", isCover: true);
        var other = museum.AddImage("https://example.com/2.jpg", "Sala", isCover: false);

        museum.RemoveImage(cover.Id);

        Assert.True(other.IsCover);
    }

    [Fact]
    public void Opening_hours_reject_duplicated_days_and_invalid_ranges()
    {
        var museum = CreateMuseum();

        var duplicated = museum.ReplaceOpeningHours(
        [
            new OpeningHourDefinition(DayOfWeek.Tuesday, new TimeOnly(9, 0), new TimeOnly(17, 0), false),
            new OpeningHourDefinition(DayOfWeek.Tuesday, new TimeOnly(10, 0), new TimeOnly(18, 0), false)
        ]);
        var invalid = museum.ReplaceOpeningHours([new OpeningHourDefinition(DayOfWeek.Monday, new TimeOnly(17, 0), new TimeOnly(9, 0), false)]);
        var closed = museum.ReplaceOpeningHours([new OpeningHourDefinition(DayOfWeek.Monday, null, null, true)]);

        Assert.Equal("museum.duplicated_day", duplicated.Error!.Code);
        Assert.Equal("museum.invalid_hours", invalid.Error!.Code);
        Assert.True(closed.IsSuccess);
        Assert.Single(museum.OpeningHours);
    }
}
