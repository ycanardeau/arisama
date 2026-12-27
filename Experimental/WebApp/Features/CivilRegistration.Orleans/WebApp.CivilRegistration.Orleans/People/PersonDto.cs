namespace WebApp.CivilRegistration.Orleans.People;

internal sealed record MaritalStateMachineDto(int Version, MaritalStatusDto[] States);

internal sealed record PersonDto(
	int Id,
	ApiGender Gender,
	int Age,
	MaritalStateMachineDto MaritalStateMachine
);
