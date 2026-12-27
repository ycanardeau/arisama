namespace WebApp.CivilRegistration.Orleans.Infrastructure.Errors;

// Factories that fix TError, for the grains, which need a Result to chain onto, such as .AsTask().
internal static class CivilRegistrationOrleansResults
{
	public static Result<Unit, CivilRegistrationOrleansError> Ok() => new Unit();

	public static Result<Unit, CivilRegistrationOrleansError> Fail(
		CivilRegistrationOrleansError error
	) => error;
}
