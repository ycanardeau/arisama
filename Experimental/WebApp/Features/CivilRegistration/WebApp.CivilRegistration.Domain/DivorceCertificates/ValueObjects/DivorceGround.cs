using System.Collections.Immutable;
using System.Text.Json.Serialization;
using WebApp.CivilRegistration.Domain.MarriageCertificates.ValueObjects;

namespace WebApp.CivilRegistration.Domain.DivorceCertificates.ValueObjects;

/// <summary>
/// How a divorce was reached. It decides which items the certificate needs, so each way is a
/// case with its own: a judgment has no witnesses, and an agreement no date it became final.
/// </summary>
[GenerateMatch]
[JsonDerivedType(typeof(Agreement), typeDiscriminator: nameof(Agreement))]
[JsonDerivedType(typeof(Judgment), typeDiscriminator: nameof(Judgment))]
internal closed record DivorceGround
{
	private DivorceGround() { }

	public sealed record Agreement(ImmutableArray<Witness> Witnesses) : DivorceGround;

	public sealed record Judgment(DateOnly FinalizedOn) : DivorceGround;
}
