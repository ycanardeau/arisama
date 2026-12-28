using System.Collections.Immutable;
using WebApp.CivilRegistration.Domain.DeathCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.DivorceCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.MarriageCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.People.ValueObjects;

namespace WebApp.CivilRegistration.Domain.Registrations;

/// <summary>
/// What can be asked of the registry. A command holds everything the decision needs besides the
/// people, also new IDs and today's date, so that deciding is a pure function.
/// </summary>
internal closed record CivilRegistrationCommand
{
	private CivilRegistrationCommand() { }

	public sealed record RegisterPerson(
		PersonId PersonId,
		string Name,
		Age Age,
		Gender Gender,
		MarriageCertificateId? ParentsMarriageCertificateId
	) : CivilRegistrationCommand;

	public sealed record RegisterMarriage(
		MarriageCertificateId CertificateId,
		PersonId HusbandId,
		PersonId WifeId,
		Spouse SurnameOf,
		ImmutableArray<PersonId> WitnessIds
	) : CivilRegistrationCommand;

	public sealed record RegisterDivorce(
		DivorceCertificateId CertificateId,
		MarriageCertificateId MarriageCertificateId,
		PersonId HusbandId,
		PersonId WifeId,
		RequestedDivorceGround Ground,
		ImmutableArray<Custody> Custody,
		DateOnly Today
	) : CivilRegistrationCommand;

	public sealed record RegisterDeath(
		DeathCertificateId CertificateId,
		PersonId DeceasedId,
		DateOnly DiedOn,
		string Place,
		DateOnly Today
	) : CivilRegistrationCommand;
}
