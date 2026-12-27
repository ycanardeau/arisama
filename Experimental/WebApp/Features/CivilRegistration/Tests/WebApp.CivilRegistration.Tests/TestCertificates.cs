using WebApp.CivilRegistration.Domain.DeathCertificates.Entities;
using WebApp.CivilRegistration.Domain.DivorceCertificates.Entities;
using WebApp.CivilRegistration.Domain.MarriageCertificates.Entities;
using CreateDeath = WebApp.CivilRegistration.Domain.DeathCertificates.Entities.CreateCommand;
using CreateDivorce = WebApp.CivilRegistration.Domain.DivorceCertificates.Entities.CreateCommand;
using CreateMarriage = WebApp.CivilRegistration.Domain.MarriageCertificates.Entities.CreateCommand;

namespace WebApp.CivilRegistration.Tests;

/// <summary>Certificates that are expected to be granted; the test fails if one is not.</summary>
internal static class TestCertificates
{
	public static MarriageCertificate Marry(Person husband, Person wife)
	{
		return MarriageCertificate
			.Create(new CreateMarriage(Husband: husband, Wife: wife))
			.ValueOrThrow();
	}

	public static DivorceCertificate Divorce(MarriageCertificate marriageCertificate)
	{
		return DivorceCertificate.Create(new CreateDivorce(marriageCertificate)).ValueOrThrow();
	}

	public static DeathCertificate Decease(Person deceased, Person? widowed = null)
	{
		return DeathCertificate
			.Create(new CreateDeath(Deceased: deceased, Widowed: widowed))
			.ValueOrThrow();
	}
}
