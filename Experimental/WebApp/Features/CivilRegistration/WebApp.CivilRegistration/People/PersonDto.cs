using WebApp.CivilRegistration.Domain.People.Entities;
using WebApp.CivilRegistration.Domain.People.ValueObjects;

namespace WebApp.CivilRegistration.People;

internal sealed record MaritalStateMachineDto(int Version, MaritalStatusDto[] States)
{
	public static MaritalStateMachineDto From(MaritalStateMachine value)
	{
		return new MaritalStateMachineDto(
			Version: value.Version.Value,
			States: [.. value.States.Select(MaritalStatusDto.From)]
		);
	}
}

internal sealed record PersonDto(
	Guid Id,
	ApiGender Gender,
	int Age,
	MaritalStateMachineDto MaritalStateMachine
)
{
	public static PersonDto From(Person value)
	{
		return new PersonDto(
			Id: value.Id.Value,
			Gender: value.Gender.Match(Male: _ => ApiGender.Male, Female: _ => ApiGender.Female),
			Age: value.Age.Value,
			MaritalStateMachine: MaritalStateMachineDto.From(value.MaritalStateMachine)
		);
	}
}
