namespace RealtimeDictionary.Tests.Support;

/// <summary>
/// The time the tray app sees, set by the test, and the time zone of the PC it runs on. The
/// app's timers wait for this time, not the real one: a timer whose time has come when the test
/// moves the clock goes off then, on the test's thread, once however far the clock moved.
/// </summary>
public sealed class TestClock : TimeProvider
{
    private readonly List<TestTimer> _timers = [];

    public DateTimeOffset Now
    {
        get { lock (_timers) return field; }
        set
        {
            lock (_timers) field = value;
            GoOff();
        }
    } = new(2026, 12, 5, 10, 30, 0, TimeSpan.Zero);

    /// <summary>Moves the clock on.</summary>
    public void Advance(TimeSpan by) => Now += by;

    /// <summary>The PC's time zone; by default the real one.</summary>
    public TimeZoneInfo Zone { get; set; } = TimeZoneInfo.Local;

    public override DateTimeOffset GetUtcNow() => Now;

    public override TimeZoneInfo LocalTimeZone => Zone;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new TestTimer(this, callback, state);
        timer.Change(dueTime, period);
        return timer;
    }

    /// <summary>The timers whose time has come go off, each once.</summary>
    private void GoOff()
    {
        List<TestTimer> due;
        lock (_timers)
        {
            var now = Now;
            due = [.. _timers.Where(t => t.DueAt <= now)];
            foreach (var timer in due)
                if (timer.Period is { } period) timer.DueAt = now + period;
                else _timers.Remove(timer);
        }
        foreach (var timer in due) timer.Fire();
    }

    private sealed class TestTimer(TestClock clock, TimerCallback callback, object? state) : ITimer
    {
        public DateTimeOffset DueAt { get; set; }

        /// <summary>How often it goes off after its first time; null for once.</summary>
        public TimeSpan? Period { get; private set; }

        public void Fire() => callback(state);

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            lock (clock._timers)
            {
                clock._timers.Remove(this);
                if (dueTime == Timeout.InfiniteTimeSpan) return true;
                DueAt = clock.Now + dueTime;
                Period = period == Timeout.InfiniteTimeSpan || period == TimeSpan.Zero ? null : period;
                clock._timers.Add(this);
            }
            return true;
        }

        public void Dispose()
        {
            lock (clock._timers) clock._timers.Remove(this);
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
