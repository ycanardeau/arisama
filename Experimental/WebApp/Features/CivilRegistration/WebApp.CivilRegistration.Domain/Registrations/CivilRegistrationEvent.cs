using System.Collections.Immutable;
using System.Text.Json.Serialization;
using WebApp.CivilRegistration.Domain.DeathCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.DivorceCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.MarriageCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.People.ValueObjects;

namespace WebApp.CivilRegistration.Domain.Registrations;

/// <summary>
/// What was registered, with everything the certificate said. A marriage or a divorce is one
/// event about two people, so it cannot apply to only one of them.
/// </summary>
[GenerateMatch]
[JsonDerivedType(typeof(PersonRegistered), typeDiscriminator: nameof(PersonRegistered))]
[JsonDerivedType(typeof(Married), typeDiscriminator: nameof(Married))]
[JsonDerivedType(typeof(Divorced), typeDiscriminator: nameof(Divorced))]
[JsonDerivedType(typeof(Died), typeDiscriminator: nameof(Died))]
[JsonDerivedType(typeof(Widowed), typeDiscriminator: nameof(Widowed))]
internal closed record CivilRegistrationEvent
{
	private CivilRegistrationEvent() { }

	public sealed record PersonRegistered(
		PersonId PersonId,
		string Name,
		Age Age,
		Gender Gender,
		MarriageCertificateId? ParentsMarriageCertificateId
	) : CivilRegistrationEvent;

	public sealed record Married(
		MarriageCertificateId CertificateId,
		PersonId HusbandId,
		Age HusbandAge,
		PersonId WifeId,
		Age WifeAge,
		Spouse SurnameOf,
		ImmutableArray<Witness> Witnesses
	) : CivilRegistrationEvent;

	public sealed record Divorced(
		DivorceCertificateId CertificateId,
		MarriageCertificateId MarriageCertificateId,
		PersonId HusbandId,
		Age HusbandAge,
		PersonId WifeId,
		Age WifeAge,
		DivorceGround Ground,
		ImmutableArray<Custody> Custody
	) : CivilRegistrationEvent;

	public sealed record Died(
		DeathCertificateId CertificateId,
		PersonId PersonId,
		Age Age,
		DateOnly DiedOn,
		string Place
	) : CivilRegistrationEvent;

	/// <summary>Follows from the spouse's death; nobody registers it.</summary>
	public sealed record Widowed(
		DeathCertificateId DeathCertificateId,
		MarriageCertificateId MarriageCertificateId,
		PersonId PersonId,
		Age Age,
		PersonId DeceasedSpouseId
	) : CivilRegistrationEvent;
}
