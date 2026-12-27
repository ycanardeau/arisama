using WebApp.CivilRegistration.Orleans.Infrastructure.Converters;

namespace WebApp.CivilRegistration.Orleans.Tests.Converters;

public class ResultSurrogateConverterTests
{
	private static Result<Unit, CivilRegistrationOrleansError> RoundTrip(
		Result<Unit, CivilRegistrationOrleansError> value
	)
	{
		var converter = new ResultSurrogateConverter();
		return converter.ConvertFromSurrogate(converter.ConvertToSurrogate(value));
	}

	[Fact]
	public void Ok_SurvivesTheRoundTrip()
	{
		Result<Unit, CivilRegistrationOrleansError> value = new Unit();

		RoundTrip(value).Should().Be(value);
	}

	[Fact]
	public void EveryError_SurvivesTheRoundTrip()
	{
		CivilRegistrationOrleansError[] errors =
		[
			new CivilRegistrationOrleansError.AlreadyInitialized(),
			new CivilRegistrationOrleansError.InvalidMaritalState(),
		];

		foreach (var error in errors)
		{
			Result<Unit, CivilRegistrationOrleansError> value = error;

			RoundTrip(value).Should().Be(value);
		}
	}
}
