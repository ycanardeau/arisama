using WebApp.Shared.Errors;

namespace WebApp.CivilRegistration.Orleans.Infrastructure.Errors;

/// <summary>Why a grain cannot do what it is asked.</summary>
[GenerateMatch]
internal closed record CivilRegistrationOrleansError
{
	private CivilRegistrationOrleansError() { }

	/// <summary>The marital state machine has already been initialized.</summary>
	[Status(409)]
	public sealed record AlreadyInitialized : CivilRegistrationOrleansError;

	/// <summary>The requested transition is not valid from the current marital state.</summary>
	public sealed record InvalidMaritalState : CivilRegistrationOrleansError;
}
