using System.Collections.Immutable;

namespace WebApp.CivilRegistration.Domain.MarriageCertificates.Errors;

/// <summary>Why someone cannot be a witness.</summary>
[GenerateMatch]
internal enum WitnessProblem
{
	OneOfTheCouple = 1,
	AlreadyAWitness = 2,
	Deceased = 3,
	Minor = 4,
}

/// <param name="Index">
/// The position among the witnesses, since the same person can be there more than once.
/// </param>
internal sealed record IneligibleWitness(int Index, WitnessProblem Problem);

/// <summary>
/// What is wrong with the witnesses, whether of a marriage or of a divorce by agreement.
/// </summary>
[GenerateMatch]
internal closed record WitnessError
{
	private WitnessError() { }

	public sealed record NotEnough(int Required) : WitnessError;

	public sealed record Ineligible(ImmutableArray<IneligibleWitness> Witnesses) : WitnessError;
}
