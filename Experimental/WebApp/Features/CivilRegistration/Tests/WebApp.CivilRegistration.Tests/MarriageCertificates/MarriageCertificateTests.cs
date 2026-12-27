using WebApp.CivilRegistration.Domain.MarriageCertificates.Entities;
using WebApp.CivilRegistration.Domain.MarriageCertificates.Errors;

namespace WebApp.CivilRegistration.Tests.MarriageCertificates;

public class MarriageCertificateTests
{
	[Fact]
	public void Create_WithTheSamePersonTwice_FailsWithSameIndividual()
	{
		var person = TestPeople.Male(30);

		var result = MarriageCertificate.Create(new CreateCommand(Husband: person, Wife: person));

		result.ErrorOrNull().Should().BeOfType<MarriageError.SameIndividual>();
	}

	[Fact]
	public void Create_WithSameSexCouple_FailsWithSameSexMarriage()
	{
		var result = MarriageCertificate.Create(
			new CreateCommand(Husband: TestPeople.Male(30), Wife: TestPeople.Male(28))
		);

		result.ErrorOrNull().Should().BeOfType<MarriageError.SameSexMarriage>();
	}

	[Fact]
	public void Create_WithFemaleHusband_FailsWithIneligibleHusband()
	{
		var result = MarriageCertificate.Create(
			new CreateCommand(Husband: TestPeople.Female(30), Wife: TestPeople.Male(28))
		);

		result.ErrorOrNull().Should().BeOfType<MarriageError.IneligibleHusband>();
	}

	[Fact]
	public void Create_WithUnderageHusband_FailsWithNotMarriageable()
	{
		// The minimum marriageable age for males is 18.
		var result = MarriageCertificate.Create(
			new CreateCommand(Husband: TestPeople.Male(17), Wife: TestPeople.Female(20))
		);

		result.ErrorOrNull().Should().BeOfType<MarriageError.NotMarriageable>();
	}

	[Fact]
	public void Create_WithUnderageWife_FailsWithNotMarriageable()
	{
		// The minimum marriageable age for females is 16.
		var result = MarriageCertificate.Create(
			new CreateCommand(Husband: TestPeople.Male(30), Wife: TestPeople.Female(15))
		);

		result.ErrorOrNull().Should().BeOfType<MarriageError.NotMarriageable>();
	}

	[Fact]
	public void Create_WhenTheWifeIsMarried_FailsWithInvalidMaritalState()
	{
		var wife = TestPeople.Female(28);
		TestCertificates.Marry(TestPeople.Male(30), wife);

		var result = MarriageCertificate.Create(new CreateCommand(TestPeople.Male(40), wife));

		result.ErrorOrNull().Should().BeOfType<MarriageError.InvalidMaritalState>();
	}

	[Fact]
	public void Create_WithEligibleCouple_Succeeds()
	{
		var husband = TestPeople.Male(30);
		var wife = TestPeople.Female(28);

		var result = MarriageCertificate.Create(new CreateCommand(husband, wife));

		result.ErrorOrNull().Should().BeNull();
		var certificate = result.ValueOrThrow();
		certificate.Husband.Should().BeSameAs(husband);
		certificate.Wife.Should().BeSameAs(wife);
	}

	[Fact]
	public void Create_WithEligibleCouple_MarriesThemToEachOther()
	{
		var husband = TestPeople.Male(30);
		var wife = TestPeople.Female(28);

		var certificate = TestCertificates.Marry(husband, wife);

		husband
			.MaritalStateMachine.CurrentState.Should()
			.Be(
				new MaritalStatus.Married(
					new MarriageInformation(certificate.Id, MarriedAtAge: new(30), wife.Id)
				)
			);
		wife.MaritalStateMachine.CurrentState.Should()
			.Be(
				new MaritalStatus.Married(
					new MarriageInformation(certificate.Id, MarriedAtAge: new(28), husband.Id)
				)
			);
	}

	[Fact]
	public void Create_AtTheMinimumAges_Succeeds()
	{
		var result = MarriageCertificate.Create(
			new CreateCommand(Husband: TestPeople.Male(18), Wife: TestPeople.Female(16))
		);

		result.ErrorOrNull().Should().BeNull();
	}

	[Fact]
	public void Create_WhenTheHusbandIsMarried_FailsAndLeavesTheWifeSingle()
	{
		var husband = TestPeople.Male(30);
		TestCertificates.Marry(husband, TestPeople.Female(28));
		var wife = TestPeople.Female(25);

		var result = MarriageCertificate.Create(new CreateCommand(husband, wife));

		result.ErrorOrNull().Should().BeOfType<MarriageError.InvalidMaritalState>();
		wife.MaritalStateMachine.CurrentState.Should().BeOfType<MaritalStatus.Single>();
	}
}
