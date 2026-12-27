using WebApp.CivilRegistration.Domain.MarriageCertificates.Errors;
using WebApp.CivilRegistration.Domain.People.Errors;
using WebApp.CivilRegistration.Domain.People.Events;

namespace WebApp.CivilRegistration.Tests.People;

public class MaritalStateMachineTests
{
	private static Person CreatePersonIn(string state)
	{
		var person = TestPeople.Male(30);
		var spouse = TestPeople.Female(28);

		switch (state)
		{
			case nameof(MaritalStatus.Single):
				break;
			case nameof(MaritalStatus.Married):
				TestCertificates.Marry(person, spouse);
				break;
			case nameof(MaritalStatus.Divorced):
				TestCertificates.Divorce(TestCertificates.Marry(person, spouse));
				break;
			case nameof(MaritalStatus.Widowed):
				TestCertificates.Marry(person, spouse);
				TestCertificates.Decease(spouse, widowed: person);
				break;
			case nameof(MaritalStatus.Deceased):
				TestCertificates.Decease(person);
				break;
			default:
				throw new ArgumentOutOfRangeException(nameof(state), state, null);
		}

		person.MaritalStateMachine.CurrentState.GetType().Name.Should().Be(state);

		return person;
	}

	// Another couple's certificates, for the commands that need one.
	private static MarryCommand CreateMarryCommand()
	{
		var wife = TestPeople.Female(28);
		return new(TestCertificates.Marry(TestPeople.Male(30), wife), MarryWith: wife);
	}

	private static DivorceCommand CreateDivorceCommand()
	{
		return new(
			TestCertificates.Divorce(
				TestCertificates.Marry(TestPeople.Male(30), TestPeople.Female(28))
			)
		);
	}

	private static DeceaseCommand CreateDeceaseCommand()
	{
		return new(TestCertificates.Decease(TestPeople.Male(30)));
	}

	private static void AssertMoved<TState>(Person person, int previousVersion)
	{
		person.MaritalStateMachine.CurrentState.Should().BeOfType<TState>();
		person.MaritalStateMachine.Version.Value.Should().Be(previousVersion + 1);
	}

	private static void AssertNotMoved(Person person, string state, int previousVersion)
	{
		person.MaritalStateMachine.CurrentState.GetType().Name.Should().Be(state);
		person.MaritalStateMachine.Version.Value.Should().Be(previousVersion);
	}

	[Fact]
	public void NewlyCreatedPerson_StartsSingle()
	{
		var person = TestPeople.Male(30);

		person.MaritalStateMachine.CurrentState.Should().BeOfType<MaritalStatus.Single>();
		person.MaritalStateMachine.Version.Value.Should().Be(1);
	}

	[Theory]
	[InlineData(nameof(MaritalStatus.Single))]
	[InlineData(nameof(MaritalStatus.Divorced))]
	[InlineData(nameof(MaritalStatus.Widowed))]
	public void Marry_WhenUnmarried_BecomesMarried(string state)
	{
		var person = CreatePersonIn(state);
		var version = person.MaritalStateMachine.Version.Value;

		var result = person.Marry(CreateMarryCommand());

		result.ErrorOrNull().Should().BeNull();
		AssertMoved<MaritalStatus.Married>(person, version);
	}

	[Theory]
	[InlineData(nameof(MaritalStatus.Married))]
	[InlineData(nameof(MaritalStatus.Deceased))]
	public void Marry_WhenMarriedOrDeceased_FailsWithInvalidMaritalState(string state)
	{
		var person = CreatePersonIn(state);
		var version = person.MaritalStateMachine.Version.Value;

		var result = person.Marry(CreateMarryCommand());

		result.ErrorOrNull().Should().BeOfType<MarriageError.InvalidMaritalState>();
		AssertNotMoved(person, state, version);
	}

	[Fact]
	public void Divorce_WhenMarried_BecomesDivorced()
	{
		var person = CreatePersonIn(nameof(MaritalStatus.Married));
		var version = person.MaritalStateMachine.Version.Value;

		var result = person.Divorce(CreateDivorceCommand());

		result.ErrorOrNull().Should().BeNull();
		AssertMoved<MaritalStatus.Divorced>(person, version);
	}

	[Theory]
	[InlineData(nameof(MaritalStatus.Single))]
	[InlineData(nameof(MaritalStatus.Divorced))]
	[InlineData(nameof(MaritalStatus.Widowed))]
	[InlineData(nameof(MaritalStatus.Deceased))]
	public void Divorce_WhenNotMarried_FailsWithInvalidMaritalState(string state)
	{
		var person = CreatePersonIn(state);
		var version = person.MaritalStateMachine.Version.Value;

		var result = person.Divorce(CreateDivorceCommand());

		result.ErrorOrNull().Should().BeOfType<InvalidMaritalState>();
		AssertNotMoved(person, state, version);
	}

	[Fact]
	public void BecomeWidowed_WhenMarried_BecomesWidowed()
	{
		var person = CreatePersonIn(nameof(MaritalStatus.Married));
		var version = person.MaritalStateMachine.Version.Value;

		var result = person.BecomeWidowed(new BecomeWidowedCommand());

		result.ErrorOrNull().Should().BeNull();
		AssertMoved<MaritalStatus.Widowed>(person, version);
	}

	[Theory]
	[InlineData(nameof(MaritalStatus.Single))]
	[InlineData(nameof(MaritalStatus.Divorced))]
	[InlineData(nameof(MaritalStatus.Widowed))]
	[InlineData(nameof(MaritalStatus.Deceased))]
	public void BecomeWidowed_WhenNotMarried_FailsWithInvalidMaritalState(string state)
	{
		var person = CreatePersonIn(state);
		var version = person.MaritalStateMachine.Version.Value;

		var result = person.BecomeWidowed(new BecomeWidowedCommand());

		result.ErrorOrNull().Should().BeOfType<InvalidMaritalState>();
		AssertNotMoved(person, state, version);
	}

	[Theory]
	[InlineData(nameof(MaritalStatus.Single))]
	[InlineData(nameof(MaritalStatus.Married))]
	[InlineData(nameof(MaritalStatus.Divorced))]
	[InlineData(nameof(MaritalStatus.Widowed))]
	public void Decease_WhenAlive_BecomesDeceased(string state)
	{
		var person = CreatePersonIn(state);
		var version = person.MaritalStateMachine.Version.Value;

		var result = person.Decease(CreateDeceaseCommand());

		result.ErrorOrNull().Should().BeNull();
		AssertMoved<MaritalStatus.Deceased>(person, version);
	}

	[Fact]
	public void Decease_WhenDeceased_FailsWithInvalidMaritalState()
	{
		var person = CreatePersonIn(nameof(MaritalStatus.Deceased));
		var version = person.MaritalStateMachine.Version.Value;

		var result = person.Decease(CreateDeceaseCommand());

		result.ErrorOrNull().Should().BeOfType<InvalidMaritalState>();
		AssertNotMoved(person, nameof(MaritalStatus.Deceased), version);
	}

	[Fact]
	public void EveryTransition_RaisesMaritalStatusChanged()
	{
		var stateMachine = CreatePersonIn(nameof(MaritalStatus.Divorced)).MaritalStateMachine;

		stateMachine
			.DomainEvents.Should()
			.Equal(
				stateMachine.States.Select(x => new MaritalStatusChangedDomainEvent(
					stateMachine,
					x
				))
			);
		stateMachine.States.Should().HaveCount(3);
	}
}
