using System.Text.Json.Serialization;
using WebApp.CivilRegistration.Domain.MarriageCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.People.Transitions;

namespace WebApp.CivilRegistration.Domain.People.ValueObjects;

/// <summary>
/// Only what the next decision needs. How a person got here, with whom and at what age, is in
/// the events.
/// </summary>
[GenerateMatch]
[JsonDerivedType(typeof(Single), typeDiscriminator: nameof(Single))]
[JsonDerivedType(typeof(Married), typeDiscriminator: nameof(Married))]
[JsonDerivedType(typeof(Divorced), typeDiscriminator: nameof(Divorced))]
[JsonDerivedType(typeof(Widowed), typeDiscriminator: nameof(Widowed))]
[JsonDerivedType(typeof(Deceased), typeDiscriminator: nameof(Deceased))]
internal closed record MaritalStatus
{
	private MaritalStatus() { }

	public sealed record Single : MaritalStatus, ICanDecease, ICanMarry;

	public sealed record Married(MarriageCertificateId MarriageCertificateId, PersonId SpouseId)
		: MaritalStatus,
			ICanDecease,
			ICanDivorce;

	public sealed record Divorced : MaritalStatus, ICanDecease, ICanMarry;

	public sealed record Widowed : MaritalStatus, ICanDecease, ICanMarry;

	public sealed record Deceased : MaritalStatus;
}
