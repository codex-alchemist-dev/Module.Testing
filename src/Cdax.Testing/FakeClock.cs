namespace Cdax.Testing;

/// <summary>
/// A controllable <see cref="TimeProvider"/> for tests. Timers fire only when the test advances time, in due-time
/// order, so a test reads the same sequence of events on every run. Has no package dependency.
/// </summary>
public sealed class FakeClock : TimeProvider
{
    /// <summary>The start instant when none is given. Fixed, so logged clock values are comparable across runs.</summary>
    public static readonly DateTimeOffset DefaultStart = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly object _gate = new();
    private readonly List<FakeTimer> _timers = [];
    private DateTimeOffset _utcNow;
    private TimeZoneInfo _localTimeZone;
    private long _nextTimerId;

    /// <summary>Creates a clock at <paramref name="start"/>, or at <see cref="DefaultStart"/>.</summary>
    /// <param name="start">The starting UTC instant. Defaults to <see cref="DefaultStart"/>.</param>
    /// <param name="localTimeZone">The local time zone. Defaults to UTC.</param>
    public FakeClock(DateTimeOffset? start = null, TimeZoneInfo? localTimeZone = null)
    {
        _utcNow = start ?? DefaultStart;
        _localTimeZone = localTimeZone ?? TimeZoneInfo.Utc;
    }

    /// <inheritdoc/>
    public override TimeZoneInfo LocalTimeZone
    {
        get
        {
            lock (_gate)
            {
                return _localTimeZone;
            }
        }
    }

    /// <inheritdoc/>
    public override DateTimeOffset GetUtcNow()
    {
        lock (_gate)
        {
            return _utcNow;
        }
    }

    /// <summary>Creates a timer on this clock. It fires during <see cref="Advance"/> when its due time is reached.</summary>
    /// <param name="callback">Invoked with <paramref name="state"/> when the timer fires.</param>
    /// <param name="state">Passed to <paramref name="callback"/>; may be <c>null</c>.</param>
    /// <param name="dueTime">Delay until the first firing, or <see cref="Timeout.InfiniteTimeSpan"/> for never.</param>
    /// <param name="period">Interval between later firings, or <see cref="Timeout.InfiniteTimeSpan"/> for one shot.</param>
    /// <returns>The timer. Dispose it to stop it.</returns>
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        ArgumentNullException.ThrowIfNull(callback);
        var timer = new FakeTimer(this, callback, state, _nextTimerId++);
        timer.Change(dueTime, period);
        return timer;
    }

    /// <summary>Moves the clock forward and fires any timers that come due, in due-time order.</summary>
    public void Advance(TimeSpan by)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(by, TimeSpan.Zero, nameof(by));

        DateTimeOffset target;
        lock (_gate)
        {
            target = _utcNow + by;
        }

        while (true)
        {
            FakeTimer? due = null;
            lock (_gate)
            {
                foreach (var timer in _timers)
                {
                    if (timer.IsScheduled && timer.DueAt <= target
                        && (due is null || timer.DueAt < due.DueAt
                            || (timer.DueAt == due.DueAt && timer.Id < due.Id)))
                    {
                        due = timer;
                    }
                }

                if (due is null)
                {
                    _utcNow = target;
                    return;
                }

                // Time moves to the timer's due instant before its callback runs, as a real scheduler would.
                _utcNow = due.DueAt;
                if (due.Period > TimeSpan.Zero)
                {
                    due.DueAt += due.Period;
                }
                else
                {
                    due.IsScheduled = false;
                }
            }

            due.Fire();
        }
    }

    /// <summary>Sets the UTC instant. Timers are not fired; use <see cref="Advance"/> to move time forward.</summary>
    public void SetUtcNow(DateTimeOffset utcNow)
    {
        lock (_gate)
        {
            _utcNow = utcNow;
        }
    }

    /// <summary>Sets the time zone reported by <see cref="LocalTimeZone"/>. The UTC instant is unchanged.</summary>
    /// <param name="localTimeZone">The time zone to report.</param>
    public void SetLocalTimeZone(TimeZoneInfo localTimeZone)
    {
        ArgumentNullException.ThrowIfNull(localTimeZone);
        lock (_gate)
        {
            _localTimeZone = localTimeZone;
        }
    }

    /// <summary>Describes the clock's current UTC instant and local time zone.</summary>
    public override string ToString() => $"FakeClock(utc={GetUtcNow():O}, local={LocalTimeZone.Id})";

    private void Register(FakeTimer timer)
    {
        lock (_gate)
        {
            if (!_timers.Contains(timer))
            {
                _timers.Add(timer);
            }
        }
    }

    private void Unregister(FakeTimer timer)
    {
        lock (_gate)
        {
            _timers.Remove(timer);
        }
    }

    private sealed class FakeTimer(FakeClock clock, TimerCallback callback, object? state, long id) : ITimer
    {
        private readonly object _timerGate = new();
        private bool _disposed;

        public long Id { get; } = id;

        public DateTimeOffset DueAt { get; set; }

        public TimeSpan Period { get; private set; }

        public bool IsScheduled { get; set; }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(dueTime, TimeSpan.Zero, nameof(dueTime));
            lock (_timerGate)
            {
                if (_disposed)
                {
                    return false;
                }
            }

            // Timeout.InfiniteTimeSpan means "never" for the due time and "once" for the period.
            lock (clock._gate)
            {
                Period = period == Timeout.InfiniteTimeSpan ? TimeSpan.Zero : period;
                if (dueTime == Timeout.InfiniteTimeSpan)
                {
                    IsScheduled = false;
                }
                else
                {
                    DueAt = clock._utcNow + dueTime;
                    IsScheduled = true;
                }
            }

            clock.Register(this);
            return true;
        }

        public void Fire() => callback(state);

        public void Dispose()
        {
            lock (_timerGate)
            {
                _disposed = true;
            }

            lock (clock._gate)
            {
                IsScheduled = false;
            }

            clock.Unregister(this);
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
