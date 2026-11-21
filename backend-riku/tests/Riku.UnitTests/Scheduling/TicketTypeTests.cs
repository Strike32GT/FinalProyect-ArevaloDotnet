using Riku.Domain.Scheduling;

namespace Riku.UnitTests.Scheduling;

public sealed class TicketTypeTests
{
    private static TicketType CreateType() => TicketType.Create(Guid.NewGuid(), "Adulto", "18 a 64 años", 18, 64).Value;

    [Fact]
    public void New_open_price_closes_previous_open_price_the_day_before()
    {
        var type = CreateType();
        var first = type.AddPrice(30m, "PEN", new DateOnly(2026, 1, 1), null).Value;

        var second = type.AddPrice(35m, "pen", new DateOnly(2026, 6, 1), null);

        Assert.True(second.IsSuccess);
        Assert.Equal(new DateOnly(2026, 5, 31), first.ValidTo);
        Assert.Equal("PEN", second.Value.Currency);
    }

    [Theory]
    [InlineData("2026-03-15", 30)]
    [InlineData("2026-05-31", 30)]
    [InlineData("2026-06-01", 35)]
    [InlineData("2027-01-01", 35)]
    public void Resolve_price_uses_the_price_valid_for_the_visit_date(string date, decimal expected)
    {
        var type = CreateType();
        type.AddPrice(30m, "PEN", new DateOnly(2026, 1, 1), null);
        type.AddPrice(35m, "PEN", new DateOnly(2026, 6, 1), null);

        var price = type.ResolvePrice(DateOnly.Parse(date));

        Assert.Equal(expected, price!.Amount);
    }

    [Fact]
    public void Resolve_price_returns_null_before_any_valid_price()
    {
        var type = CreateType();
        type.AddPrice(30m, "PEN", new DateOnly(2026, 1, 1), null);

        Assert.Null(type.ResolvePrice(new DateOnly(2025, 12, 31)));
    }

    [Fact]
    public void Overlapping_closed_price_is_rejected()
    {
        var type = CreateType();
        type.AddPrice(30m, "PEN", new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31));

        var result = type.AddPrice(20m, "PEN", new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 30));

        Assert.Equal("ticket_price.overlap", result.Error!.Code);
    }

    [Fact]
    public void Negative_price_is_rejected_and_zero_is_free()
    {
        var type = CreateType();

        Assert.True(type.AddPrice(-1m, "PEN", new DateOnly(2026, 1, 1), null).IsFailure);
        Assert.Equal(0m, type.AddPrice(0m, "PEN", new DateOnly(2026, 1, 1), null).Value.Amount);
    }

    [Fact]
    public void Deactivated_price_is_ignored()
    {
        var type = CreateType();
        var price = type.AddPrice(30m, "PEN", new DateOnly(2026, 1, 1), null).Value;

        type.DeactivatePrice(price.Id);

        Assert.Null(type.ResolvePrice(new DateOnly(2026, 2, 1)));
    }

    [Fact]
    public void Invalid_age_range_is_rejected()
    {
        var result = TicketType.Create(Guid.NewGuid(), "Niño", "", 18, 3);

        Assert.Equal("ticket_type.invalid_age_range", result.Error!.Code);
    }
}
