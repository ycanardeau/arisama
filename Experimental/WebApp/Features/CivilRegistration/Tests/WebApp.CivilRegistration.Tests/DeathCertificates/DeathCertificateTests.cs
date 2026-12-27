using WebApp.CivilRegistration.Domain.DeathCertificates.Entities;
using WebApp.CivilRegistration.Domain.People.Errors;

namespace WebApp.CivilRegistration.Tests.DeathCertificates;

public class DeathCertificateTests
{
	[Fact]
	public void Create_WhenSingle_Succeeds()
	{
		var person = TestPeople.Male(30);

		var certificate = TestCertificates.Decease(person);

		certificate.Deceased.Should().BeSameAs(person);
		certificate.Widowed.Should().BeNull();
		person
			.MaritalStateMachine.CurrentState.Should()
			.Be(
				new MaritalStatus.Deceased(
					new DeathInformation(certificate.Id, DeceasedAtAge: new(30))
				)
			);
	}

	[Fact]
	public void Create_WhenMarried_WidowsTheSpouse()
	{
		var husband = TestPeople.Male(30);
		var wife = TestPeople.Female(28);
		var marriage = TestCertificates.Marry(husband, wife);

		TestCertificates.Decease(husband, widowed: wife);

		husband.MaritalStateMachine.CurrentState.Should().BeOfType<MaritalStatus.Deceased>();
		wife.MaritalStateMachine.CurrentState.Should()
			.Be(
				new MaritalStatus.Widowed(
					new MarriageInformation(marriage.Id, MarriedAtAge: new(28), husband.Id),
					new WidowhoodInformation(WidowedAtAge: new(28), husband.Id)
				)
			);
	}

	[Fact]
	public void Create_WhenAlreadyDeceased_FailsWithInvalidMaritalState()
	{
		var person = TestPeople.Male(30);
		TestCertificates.Decease(person);

		var result = DeathCertificate.Create(new CreateCommand(person, Widowed: null));

		result.ErrorOrNull().Should().BeOfType<InvalidMaritalState>();
	}
}
