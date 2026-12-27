using WebApp.CivilRegistration.Domain.MarriageCertificates.Errors;
using WebApp.CivilRegistration.Domain.People.Entities;
using WebApp.CivilRegistration.Domain.People.ValueObjects;

namespace WebApp.CivilRegistration.Domain.People.Transitions;

internal interface ICanMarry
	: IMaritalTransition<MarryCommand, MaritalStatus.Married, MarriageError>
{
	Result<MaritalStatus.Married, MarriageError> IMaritalTransition<
		MarryCommand,
		MaritalStatus.Married,
		MarriageError
	>.Execute(MaritalStateMachine stateMachine, MarryCommand command)
	{
		return !stateMachine.Person.CanMarryAtCurrentAge
			? new MarriageError.NotMarriageable()
			: new MaritalStatus.Married(
				MarriageInformation: new(
					MarriageCertificateId: command.MarriageCertificate.Id,
					MarriedAtAge: stateMachine.Person.Age,
					MarriedWithId: command.MarryWith.Id
				)
			);
	}
}
