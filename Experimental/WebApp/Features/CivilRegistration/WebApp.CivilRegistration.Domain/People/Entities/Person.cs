using WebApp.CivilRegistration.Domain.MarriageCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.People.ValueObjects;

namespace WebApp.CivilRegistration.Domain.People.Entities;

/// <param name="ParentsMarriageCertificateId">Set for a child registered under a marriage.</param>
internal sealed record Person(
	PersonId Id,
	string Name,
	Age Age,
	Gender Gender,
	MarriageCertificateId? ParentsMarriageCertificateId,
	MaritalStatus MaritalStatus
)
{
	/// <summary>The age of majority in Japan since April 2022.</summary>
	public static readonly Age AdultAge = new(18);

	public bool CanBeHusband => Gender.CanBeHusband;

	public bool CanBeWife => Gender.CanBeWife;

	public bool CanMarryAtCurrentAge => Gender.CanMarryAtAge(Age);

	public bool IsMinorChildOf(MarriageCertificateId marriageCertificateId)
	{
		return ParentsMarriageCertificateId == marriageCertificateId
			&& Age < AdultAge
			&& MaritalStatus is not MaritalStatus.Deceased;
	}
}
