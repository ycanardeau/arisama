namespace WebApp.CivilRegistration;

internal static class TimeProviderExtensions
{
	public static DateOnly GetToday(this TimeProvider timeProvider)
	{
		return DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
	}
}
