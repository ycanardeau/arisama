using System.Collections.Immutable;
using WebApp.CivilRegistration.Domain.MarriageCertificates.Errors;
using WebApp.CivilRegistration.Domain.People.ValueObjects;

namespace WebApp.CivilRegistration.Domain.DivorceCertificates.Errors;

/// <summary>Why two people cannot divorce.</summary>
[GenerateMatch]
internal closed record DivorceError
{
	private DivorceError() { }

	/// <summary>The two are not, or no longer, married under the certificate.</summary>
	public sealed record InvalidMaritalState : DivorceError;

	/// <summary>An agreement needs this many witnesses.</summary>
	public sealed record NotEnoughWitnesses(int Required) : DivorceError;

	/// <summary>Some of the witnesses cannot be one.</summary>
	public sealed record IneligibleWitnesses(ImmutableArray<IneligibleWitness> Witnesses)
		: DivorceError;

	/// <summary>The judgment is not final yet.</summary>
	public sealed record FinalizedInTheFuture : DivorceError;

	/// <summary>It is not decided who has custody of these minor children.</summary>
	public sealed record CustodyRequired(ImmutableArray<PersonId> ChildIds) : DivorceError;

	/// <summary>Custody was given of people who are not minor children of the marriage.</summary>
	public sealed record NotMinorChildren(ImmutableArray<PersonId> PersonIds) : DivorceError;
}
