using WebApp.CivilRegistration.Domain.People.Entities;
using WebApp.CivilRegistration.Domain.People.Errors;
using WebApp.CivilRegistration.Domain.People.ValueObjects;

namespace WebApp.CivilRegistration.Domain.People.Transitions;

internal interface ICanBecomeWidowed
	: IMaritalTransition<BecomeWidowedCommand, MaritalStatus.Widowed, InvalidMaritalState>,
		IHasMarriageInformation
{
	Result<MaritalStatus.Widowed, InvalidMaritalState> IMaritalTransition<
		BecomeWidowedCommand,
		MaritalStatus.Widowed,
		InvalidMaritalState
	>.Execute(MaritalStateMachine stateMachine, BecomeWidowedCommand command)
	{
		return new MaritalStatus.Widowed(
			MarriageInformation,
			WidowhoodInformation: new(
				WidowedAtAge: stateMachine.Person.Age,
				WidowedFromId: MarriageInformation.MarriedWithId
			)
		);
	}
}
