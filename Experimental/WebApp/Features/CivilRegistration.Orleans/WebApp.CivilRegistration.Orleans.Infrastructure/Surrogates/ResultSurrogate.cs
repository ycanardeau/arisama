namespace WebApp.CivilRegistration.Orleans.Infrastructure.Surrogates;

// Which CivilRegistrationOrleansError a ResultSurrogate carries.
[GenerateSerializer]
internal enum CivilRegistrationOrleansErrorKind : byte
{
	AlreadyInitialized,
	InvalidMaritalState,
}

[GenerateSerializer]
[Alias("WebApp.CivilRegistration.Orleans.Infrastructure.Surrogates.ResultSurrogate")]
internal struct ResultSurrogate
{
	[Id(0)]
	public bool IsOk;

	[Id(1)]
	public CivilRegistrationOrleansErrorKind Error;
}
