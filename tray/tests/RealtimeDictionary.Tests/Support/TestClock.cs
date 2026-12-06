namespace RealtimeDictionary.Tests.Support;

/// <summary>The time the tray app sees, set by the test, and the time zone of the PC it runs on.</summary>
public sealed class TestClock : TimeProvider
{
    public DateTimeOffset Now { get; set; } = new(2026, 12, 5, 10, 30, 0, TimeSpan.Zero);

    /// <summary>The PC's time zone; by default the real one.</summary>
    public TimeZoneInfo Zone { get; set; } = TimeZoneInfo.Local;

    public override DateTimeOffset GetUtcNow() => Now;

    public override TimeZoneInfo LocalTimeZone => Zone;
}
