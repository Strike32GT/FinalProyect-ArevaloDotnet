using Riku.Application.Administration;

namespace Riku.UnitTests.Administration;

public sealed class AnalyticsServiceTests
{
    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(120, 100, 20)]
    [InlineData(75, 100, -25)]
    public void CalculateChange_compares_equal_periods(decimal current, decimal previous, decimal expected) =>
        Assert.Equal(expected, AnalyticsService.CalculateChange(current, previous));

    [Fact]
    public void CalculateChange_returns_null_when_a_new_value_has_no_previous_divisor() =>
        Assert.Null(AnalyticsService.CalculateChange(10, 0));
}
