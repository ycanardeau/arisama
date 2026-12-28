using System.Collections.Immutable;
using WebApp.CivilRegistration.Domain.People.ValueObjects;

namespace WebApp.CivilRegistration.Domain.DivorceCertificates.ValueObjects;

/// <summary>
/// A <see cref="DivorceGround"/> before the decision: who the witnesses are is only an ID.
/// </summary>
[GenerateMatch]
internal closed record RequestedDivorceGround
{
	private RequestedDivorceGround() { }

	public sealed record Agreement(ImmutableArray<PersonId> WitnessIds) : RequestedDivorceGround;

	public sealed record Judgment(DateOnly FinalizedOn) : RequestedDivorceGround;
}
