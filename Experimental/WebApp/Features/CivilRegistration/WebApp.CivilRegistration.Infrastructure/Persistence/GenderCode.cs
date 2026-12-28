using WebApp.CivilRegistration.Domain.People.ValueObjects;

namespace WebApp.CivilRegistration.Infrastructure.Persistence;

/// <summary>How a gender is stored, in its own column and inside an event.</summary>
internal static class GenderCode
{
	public static string From(Gender value)
	{
		return value.Match(Male: _ => nameof(Gender.Male), Female: _ => nameof(Gender.Female));
	}

	public static Gender Parse(string? code)
	{
		return code switch
		{
			nameof(Gender.Male) => new Gender.Male(),
			nameof(Gender.Female) => new Gender.Female(),
			_ => throw new InvalidOperationException($"Unknown gender '{code}'."),
		};
	}
}
