using System;
using Pegasus.Core;
using Xunit;

namespace Pegasus.Tests;

public class ClockTests
{
    [Fact]
    public void FullDayRunsAfternoonEveningLateNightNextAfternoon()
    {
        var s = new GameState();
        Assert.False(Clock.CanSleep(s));
        Clock.SpendSlot(s);
        Assert.Equal(TimeSlot.Evening, s.Slot);
        Assert.True(Clock.CanSleep(s));
        Clock.SpendSlot(s);
        Assert.Equal(TimeSlot.Late, s.Slot);
        Assert.False(Clock.CanSpendSlot(s));
        Clock.Sleep(s);
        Assert.Equal(TimeSlot.Night, s.Slot);
        Clock.Wake(s);
        Assert.Equal(2, s.Day);
        Assert.Equal(TimeSlot.Afternoon, s.Slot);
    }

    [Fact]
    public void CanSkipTheEveningByGoingToBed()
    {
        var s = new GameState { Slot = TimeSlot.Evening };
        Clock.Sleep(s);
        Assert.Equal(TimeSlot.Night, s.Slot);
    }

    [Fact]
    public void RejectsOutOfOrderSteps()
    {
        Assert.Throws<InvalidOperationException>(() => Clock.Sleep(new GameState()));
        Assert.Throws<InvalidOperationException>(() => Clock.Wake(new GameState()));
        Assert.Throws<InvalidOperationException>(() => Clock.SpendSlot(new GameState { Slot = TimeSlot.Late }));
    }

    [Fact]
    public void ThreeAmIsTheMorningAfterTheDay()
    {
        var s = new GameState { Day = 2, Slot = TimeSlot.Night };
        Assert.Equal(Clock.Date(3), Clock.Date(s));
        s.Slot = TimeSlot.Evening;
        Assert.Equal(Clock.Date(2), Clock.Date(s));
    }

    [Fact]
    public void ThePrologueIsTheNightBeforeDayOne()
    {
        var s = new GameState { Day = Clock.PrologueDay, Slot = TimeSlot.Night };
        Assert.True(Clock.IsPrologue(s));
        Assert.DoesNotContain("Night 0", Clock.Describe(s));
        Assert.Equal(Clock.Date(1), Clock.Date(s)); // 3 AM on Monday 13 July
        Clock.Wake(s);
        Assert.Equal((1, TimeSlot.Afternoon), (s.Day, s.Slot));
        Assert.False(Clock.IsPrologue(s));
        Assert.True(Clock.IsFirstDay(s));
        Assert.Equal("Day 1 · Afternoon", Clock.Describe(s));
    }

    [Fact]
    public void DayTwoIsTuesdayFourteenthOfJuly()
    {
        var date = Clock.Date(2);
        Assert.Equal((7, 14, DayOfWeek.Tuesday), (date.Month, date.Day, date.DayOfWeek));
    }
}
