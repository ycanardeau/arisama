using WebApp.CivilRegistration.Domain.MarriageCertificates.ValueObjects;

namespace WebApp.CivilRegistration.Domain.People.Transitions;

/// <summary>A status that a person can divorce from, with the marriage it would end.</summary>
internal interface ICanDivorce
{
	MarriageCertificateId MarriageCertificateId { get; }
}
