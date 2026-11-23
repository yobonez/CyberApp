using CyberApp.ApplicationService.Services;

namespace CyberApp.Tests.Unit;

public class AlertRulesTests
{
    private static readonly TimeSpan Start = TimeSpan.FromHours(22);
    private static readonly TimeSpan End = TimeSpan.FromHours(6);

    // Variant 3 rule: login between 22:00 and 06:00 (the window wraps around midnight).
    [Theory]
    [InlineData("22:00", true)]
    [InlineData("23:59", true)]
    [InlineData("00:00", true)]
    [InlineData("03:30", true)]
    [InlineData("05:59", true)]
    [InlineData("06:00", false)]
    [InlineData("12:00", false)]
    [InlineData("21:59", false)]
    public void Night_window_wraps_around_midnight(string time, bool expected) =>
        Assert.Equal(expected, AlertService.IsInNightWindow(TimeSpan.Parse(time), Start, End));

    [Theory]
    [InlineData("08:00", true)]
    [InlineData("12:00", false)]
    public void Night_window_that_does_not_wrap(string time, bool expected) =>
        Assert.Equal(expected, AlertService.IsInNightWindow(TimeSpan.Parse(time), TimeSpan.FromHours(1), TimeSpan.FromHours(9)));
}
