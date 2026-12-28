using System.Collections.Immutable;

namespace WebApp.CivilRegistration.Domain.MarriageCertificates.Errors;

/// <summary>Why two people cannot marry.</summary>
[GenerateMatch]
internal closed record MarriageError
{
	private MarriageError() { }

	/// <summary>A person cannot marry themselves.</summary>
	public sealed record SameIndividual : MarriageError;

	/// <summary>Same-sex marriage is not allowed in Japan as of writing.</summary>
	public sealed record SameSexMarriage : MarriageError;

	/// <summary>The person cannot take the role of husband.</summary>
	public sealed record IneligibleHusband : MarriageError;

	/// <summary>The person cannot take the role of wife.</summary>
	public sealed record IneligibleWife : MarriageError;

	/// <summary>The person is not of marriageable age.</summary>
	public sealed record NotMarriageable : MarriageError;

	/// <summary>The requested transition is not valid from the current marital state.</summary>
	public sealed record InvalidMaritalState : MarriageError;

	/// <summary>A marriage needs this many witnesses.</summary>
	public sealed record NotEnoughWitnesses(int Required) : MarriageError;

	/// <summary>Some of the witnesses cannot be one.</summary>
	public sealed record IneligibleWitnesses(ImmutableArray<IneligibleWitness> Witnesses)
		: MarriageError;
}
