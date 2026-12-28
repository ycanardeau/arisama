namespace WebApp.CivilRegistration.Domain.DeathCertificates.Errors;

/// <summary>Why a death cannot be registered.</summary>
[GenerateMatch]
internal closed record DeathError
{
	private DeathError() { }

	/// <summary>The person is already deceased.</summary>
	public sealed record InvalidMaritalState : DeathError;

	public sealed record DiedInTheFuture : DeathError;
}
