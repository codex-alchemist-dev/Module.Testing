using Cdax.Testing;

namespace Cdax.Testing.Tests;

public sealed class FakeClockTests
{
    [Fact]
    public void StartsAtTheFixedDefaultInstantUnlessGiven()
    {
        var clock = new FakeClock();
        Assert.Equal(FakeClock.DefaultStart, clock.GetUtcNow());
        Assert.Equal(TimeZoneInfo.Utc, clock.LocalTimeZone);
    }

    [Fact]
    public void AdvanceMovesTimeForward()
    {
        var clock = new FakeClock();
        clock.Advance(TimeSpan.FromMinutes(90));
        Assert.Equal(FakeClock.DefaultStart + TimeSpan.FromMinutes(90), clock.GetUtcNow());
    }

    [Fact]
    public void NegativeAdvanceIsRejected()
    {
        var clock = new FakeClock();
        Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(TimeSpan.FromSeconds(-1)));
    }

    [Fact]
    public void OneShotTimerFiresOnceWhenItComesDue()
    {
        var clock = new FakeClock();
        var fired = 0;
        using var timer = clock.CreateTimer(_ => fired++, null, TimeSpan.FromSeconds(10), Timeout.InfiniteTimeSpan);

        clock.Advance(TimeSpan.FromSeconds(9));
        Assert.Equal(0, fired);

        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(1, fired);

        clock.Advance(TimeSpan.FromSeconds(60));
        Assert.Equal(1, fired);
    }

    [Fact]
    public void PeriodicTimerFiresOncePerPeriodAndPassesState()
    {
        var clock = new FakeClock();
        var seen = new List<string>();
        using var timer = clock.CreateTimer(
            state => seen.Add((string)state!), "tick", TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(5));

        clock.Advance(TimeSpan.FromSeconds(12));

        Assert.Equal(["tick", "tick"], seen);
    }

    [Fact]
    public void TimersFireInDueOrderWithClockAtEachDueInstant()
    {
        var clock = new FakeClock();
        var order = new List<(string Name, DateTimeOffset At)>();
        using var late = clock.CreateTimer(_ => order.Add(("late", clock.GetUtcNow())), null,
            TimeSpan.FromSeconds(20), Timeout.InfiniteTimeSpan);
        using var early = clock.CreateTimer(_ => order.Add(("early", clock.GetUtcNow())), null,
            TimeSpan.FromSeconds(3), Timeout.InfiniteTimeSpan);

        clock.Advance(TimeSpan.FromSeconds(30));

        Assert.Equal("early", order[0].Name);
        Assert.Equal(FakeClock.DefaultStart + TimeSpan.FromSeconds(3), order[0].At);
        Assert.Equal("late", order[1].Name);
        Assert.Equal(FakeClock.DefaultStart + TimeSpan.FromSeconds(20), order[1].At);
        Assert.Equal(FakeClock.DefaultStart + TimeSpan.FromSeconds(30), clock.GetUtcNow());
    }

    [Fact]
    public void DisposedTimerNeverFires()
    {
        var clock = new FakeClock();
        var fired = false;
        var timer = clock.CreateTimer(_ => fired = true, null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
        timer.Dispose();

        clock.Advance(TimeSpan.FromMinutes(5));

        Assert.False(fired);
    }

    [Fact]
    public void ChangeReschedulesATimer()
    {
        var clock = new FakeClock();
        var fired = 0;
        using var timer = clock.CreateTimer(_ => fired++, null, TimeSpan.FromSeconds(10), Timeout.InfiniteTimeSpan);

        timer.Change(TimeSpan.FromSeconds(100), Timeout.InfiniteTimeSpan);
        clock.Advance(TimeSpan.FromSeconds(50));
        Assert.Equal(0, fired);

        clock.Advance(TimeSpan.FromSeconds(50));
        Assert.Equal(1, fired);
    }

    [Fact]
    public void SetUtcNowDoesNotFireTimers()
    {
        var clock = new FakeClock();
        var fired = false;
        using var timer = clock.CreateTimer(_ => fired = true, null, TimeSpan.FromSeconds(1), Timeout.InfiniteTimeSpan);

        clock.SetUtcNow(FakeClock.DefaultStart + TimeSpan.FromHours(1));

        Assert.False(fired);
        Assert.Equal(FakeClock.DefaultStart + TimeSpan.FromHours(1), clock.GetUtcNow());
    }
}
