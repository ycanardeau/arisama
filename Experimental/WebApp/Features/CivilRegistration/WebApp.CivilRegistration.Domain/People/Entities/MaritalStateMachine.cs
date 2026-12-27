using WebApp.CivilRegistration.Domain.Common.Entities;
using WebApp.CivilRegistration.Domain.MarriageCertificates.Errors;
using WebApp.CivilRegistration.Domain.People.Errors;
using WebApp.CivilRegistration.Domain.People.Events;
using WebApp.CivilRegistration.Domain.People.Transitions;
using WebApp.CivilRegistration.Domain.People.ValueObjects;

namespace WebApp.CivilRegistration.Domain.People.Entities;

internal class MaritalStateMachine : Entity<MaritalStateMachineId>
{
	public PersonId PersonId { get; set; }
	public Person Person { get; set; } = default!;
	public MaritalStatusVersion Version { get; set; }

	public ICollection<MaritalStatus> States { get; set; } = [];

	private MaritalStateMachine() { }

	private MaritalStatusVersion IncrementVersion()
	{
		Version++;
		return Version;
	}

	private TNextState AddState<TNextState>(TNextState nextState)
		where TNextState : MaritalStatus
	{
		IncrementVersion();

		States.Add(nextState);

		AddDomainEvent(new MaritalStatusChangedDomainEvent(this, nextState));

		return nextState;
	}

	public static MaritalStateMachine Create()
	{
		var stateMachine = new MaritalStateMachine { Id = MaritalStateMachineId.CreateVersion7() };

		stateMachine.AddState(new MaritalStatus.Single());

		return stateMachine;
	}

	public MaritalStatus CurrentState => States.Last();

	private Result<TNextState, TError> ExecuteIf<TTransition, TCommand, TNextState, TError>(
		TCommand command,
		TError invalidState
	)
		where TCommand : MaritalCommand
		where TNextState : MaritalStatus
		where TTransition : IMaritalTransition<TCommand, TNextState, TError>
	{
		return CurrentState is not TTransition transition
			? invalidState
			: transition.Execute(this, command).Map(AddState);
	}

	public Result<MaritalStatus.Married, MarriageError> Marry(MarryCommand command)
	{
		return ExecuteIf<ICanMarry, MarryCommand, MaritalStatus.Married, MarriageError>(
			command,
			new MarriageError.InvalidMaritalState()
		);
	}

	public Result<MaritalStatus.Divorced, InvalidMaritalState> Divorce(DivorceCommand command)
	{
		return ExecuteIf<ICanDivorce, DivorceCommand, MaritalStatus.Divorced, InvalidMaritalState>(
			command,
			new InvalidMaritalState()
		);
	}

	public Result<MaritalStatus.Widowed, InvalidMaritalState> BecomeWidowed(
		BecomeWidowedCommand command
	)
	{
		return ExecuteIf<
			ICanBecomeWidowed,
			BecomeWidowedCommand,
			MaritalStatus.Widowed,
			InvalidMaritalState
		>(command, new InvalidMaritalState());
	}

	public Result<MaritalStatus.Deceased, InvalidMaritalState> Decease(DeceaseCommand command)
	{
		return ExecuteIf<ICanDecease, DeceaseCommand, MaritalStatus.Deceased, InvalidMaritalState>(
			command,
			new InvalidMaritalState()
		);
	}
}
