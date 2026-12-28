using System.Collections.Immutable;
using WebApp.CivilRegistration.Domain.MarriageCertificates.ValueObjects;

namespace WebApp.CivilRegistration.Tests;

internal static class TestPeople
{
	/// <summary>Two adults, enough for a marriage or a divorce by agreement.</summary>
	public static readonly ImmutableArray<Witness> Witnesses =
	[
		new(PersonId.CreateVersion7(), "Ichiro", new(60)),
		new(PersonId.CreateVersion7(), "Umeko", new(58)),
	];

	public static readonly ImmutableArray<PersonId> WitnessIds =
	[
		.. Witnesses.Select(x => x.PersonId),
	];
}
