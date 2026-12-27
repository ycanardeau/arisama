using WebApp.CivilRegistration.Domain.Common.Entities;
using WebApp.CivilRegistration.Domain.MarriageCertificates.Errors;
using WebApp.CivilRegistration.Domain.People.Errors;
using WebApp.CivilRegistration.Domain.People.ValueObjects;

namespace WebApp.CivilRegistration.Domain.People.Entities;

internal class Person : Entity<PersonId>
{
	public required Gender Gender { get; set; }
	public required Age Age { get; set; }
	public required MaritalStateMachine MaritalStateMachine { get; set; }

	private Person() { }

	public bool CanBeHusband => Gender.CanBeHusband;

	public bool CanBeWife => Gender.CanBeWife;

	public bool CanMarryAtCurrentAge => Gender.CanMarryAtAge(Age);

	public static Person Create(Age age, Gender gender)
	{
		return new Person
		{
			Id = PersonId.CreateVersion7(),
			Age = age,
			Gender = gender,
			MaritalStateMachine = MaritalStateMachine.Create(),
		};
	}

	public Result<Person, MarriageError> Marry(MarryCommand command)
	{
		return MaritalStateMachine.Marry(command).Map(x => this);
	}

	public Result<Person, InvalidMaritalState> Divorce(DivorceCommand command)
	{
		return MaritalStateMachine.Divorce(command).Map(x => this);
	}

	public Result<Person, InvalidMaritalState> BecomeWidowed(BecomeWidowedCommand command)
	{
		return MaritalStateMachine.BecomeWidowed(command).Map(x => this);
	}

	public Result<Person, InvalidMaritalState> Decease(DeceaseCommand command)
	{
		return MaritalStateMachine.Decease(command).Map(x => this);
	}
}
