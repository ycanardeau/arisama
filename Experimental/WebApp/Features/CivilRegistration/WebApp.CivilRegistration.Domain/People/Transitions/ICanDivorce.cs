using WebApp.CivilRegistration.Domain.People.Entities;
using WebApp.CivilRegistration.Domain.People.Errors;
using WebApp.CivilRegistration.Domain.People.ValueObjects;

namespace WebApp.CivilRegistration.Domain.People.Transitions;

internal interface ICanDivorce
	: IMaritalTransition<DivorceCommand, MaritalStatus.Divorced, InvalidMaritalState>,
		IHasMarriageInformation
{
	Result<MaritalStatus.Divorced, InvalidMaritalState> IMaritalTransition<
		DivorceCommand,
		MaritalStatus.Divorced,
		InvalidMaritalState
	>.Execute(MaritalStateMachine stateMachine, DivorceCommand command)
	{
		// The certificate can be of an earlier marriage that has already ended.
		if (
			MarriageInformation.MarriageCertificateId
			!= command.DivorceCertificate.MarriageCertificate.Id
		)
		{
			return new InvalidMaritalState();
		}

		return new MaritalStatus.Divorced(
			MarriageInformation,
			DivorceInformation: new(
				DivorceCertificateId: command.DivorceCertificate.Id,
				DivorcedAtAge: stateMachine.Person.Age,
				DivorcedFromId: MarriageInformation.MarriedWithId
			)
		);
	}
}
