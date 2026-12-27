using WebApp.CivilRegistration.Domain.DivorceCertificates.Entities;
using WebApp.CivilRegistration.Domain.People.Errors;

namespace WebApp.CivilRegistration.Tests.DivorceCertificates;

public class DivorceCertificateTests
{
	[Fact]
	public void Create_WhenMarried_DivorcesThemFromEachOther()
	{
		var husband = TestPeople.Male(30);
		var wife = TestPeople.Female(28);
		var marriage = TestCertificates.Marry(husband, wife);

		var certificate = TestCertificates.Divorce(marriage);

		certificate.MarriageCertificate.Should().BeSameAs(marriage);
		husband
			.MaritalStateMachine.CurrentState.Should()
			.Be(
				new MaritalStatus.Divorced(
					new MarriageInformation(marriage.Id, MarriedAtAge: new(30), wife.Id),
					new DivorceInformation(certificate.Id, DivorcedAtAge: new(30), wife.Id)
				)
			);
		wife.MaritalStateMachine.CurrentState.Should()
			.Be(
				new MaritalStatus.Divorced(
					new MarriageInformation(marriage.Id, MarriedAtAge: new(28), husband.Id),
					new DivorceInformation(certificate.Id, DivorcedAtAge: new(28), husband.Id)
				)
			);
	}

	[Fact]
	public void Create_WhenAlreadyDivorced_FailsWithInvalidMaritalState()
	{
		var marriage = TestCertificates.Marry(TestPeople.Male(30), TestPeople.Female(28));
		TestCertificates.Divorce(marriage);

		var result = DivorceCertificate.Create(new CreateCommand(marriage));

		result.ErrorOrNull().Should().BeOfType<InvalidMaritalState>();
	}
}
