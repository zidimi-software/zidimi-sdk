using System.Windows;
using Zidimi.UI.Wpf.Controls.Clock;

namespace Zidimi.UI.Wpf.Tests;

public sealed class ClockControlTests
{
    [Fact]
    public async Task AnalogClock_DateTimeBinding_Works()
    {
        await StaTestHost.RunAsync(() =>
        {
            var testTime = new DateTime(2026, 9, 4, 15, 30, 45);
            var clock = new ZidimiAnalogClock
            {
                IsLive = false,
                DateTime = testTime,
                ShowSeconds = true,
                ShowTicks = true
            };

            Assert.Equal(testTime, clock.DateTime);
            Assert.False(clock.IsLive);
            Assert.True(clock.ShowSeconds);
            Assert.True(clock.ShowTicks);
        });
    }

    [Fact]
    public async Task DigitalClock_FormatsAndProperties_Work()
    {
        await StaTestHost.RunAsync(() =>
        {
            var testTime = new DateTime(2026, 9, 4, 14, 25, 30);
            var clock = new ZidimiDigitalClock
            {
                IsLive = false,
                DateTime = testTime,
                Is24Hour = true,
                ShowSeconds = true,
                ShowDate = true,
                DateFormat = "yyyy-MM-dd"
            };

            Assert.Equal("14", clock.HoursText);
            Assert.Equal("25", clock.MinutesText);
            Assert.Equal("30", clock.SecondsText);
            Assert.Equal("2026-09-04", clock.DateText);
        });
    }
}
