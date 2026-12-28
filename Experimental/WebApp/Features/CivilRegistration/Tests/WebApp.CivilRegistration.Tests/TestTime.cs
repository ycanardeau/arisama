namespace WebApp.CivilRegistration.Tests;

/// <summary>A clock that stands still.</summary>
internal sealed class TestTime : TimeProvider
{
	public static readonly DateOnly Today = new(2026, 12, 28);

	public static readonly TestTime Instance = new();

	public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

	public override DateTimeOffset GetUtcNow() => new(Today, new TimeOnly(12, 0), TimeSpan.Zero);
}
