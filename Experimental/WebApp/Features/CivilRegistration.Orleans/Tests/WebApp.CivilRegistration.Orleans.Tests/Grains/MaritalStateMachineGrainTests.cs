using WebApp.CivilRegistration.Orleans.Infrastructure.Grains;
using Single = WebApp.CivilRegistration.Orleans.Infrastructure.Grains.Single;

namespace WebApp.CivilRegistration.Orleans.Tests.Grains;

public class MaritalStateMachineGrainTests
{
	private readonly FakePersistentState<MaritalStateMachineState> _state = new();
	private readonly MaritalStateMachineGrain _grain;

	public MaritalStateMachineGrainTests()
	{
		_grain = new MaritalStateMachineGrain(_state);
	}

	private MaritalStatus CurrentState => _state.State.States[^1];

	private static void AssertOk(Result<Unit, CivilRegistrationOrleansError> result)
	{
		result.Should().BeOfType<Result<Unit, CivilRegistrationOrleansError>.Ok>();
	}

	private static void AssertError<TError>(Result<Unit, CivilRegistrationOrleansError> result)
		where TError : CivilRegistrationOrleansError
	{
		result
			.Should()
			.BeOfType<Result<Unit, CivilRegistrationOrleansError>.Error>()
			.Which.ErrorValue.Should()
			.BeOfType<TError>();
	}

	private async Task MoveToAsync(string state)
	{
		AssertOk(await _grain.Initialize());

		switch (state)
		{
			case nameof(Single):
				break;
			case nameof(Married):
				AssertOk(await _grain.Marry(Guid.NewGuid()));
				break;
			case nameof(Divorced):
				AssertOk(await _grain.Marry(Guid.NewGuid()));
				AssertOk(await _grain.Divorce());
				break;
			case nameof(Widowed):
				AssertOk(await _grain.Marry(Guid.NewGuid()));
				AssertOk(await _grain.BecomeWidowed());
				break;
			case nameof(Deceased):
				AssertOk(await _grain.Decease());
				break;
			default:
				throw new ArgumentOutOfRangeException(nameof(state), state, null);
		}

		CurrentState.GetType().Name.Should().Be(state);
	}

	private async Task AssertRefusedAsync(
		string state,
		Func<Task<Result<Unit, CivilRegistrationOrleansError>>> transition
	)
	{
		await MoveToAsync(state);
		var states = _state.State.States.ToArray();

		AssertError<CivilRegistrationOrleansError.InvalidMaritalState>(await transition());

		_state.State.States.Should().Equal(states);
	}

	[Fact]
	public async Task Initialize_StartsSingle()
	{
		AssertOk(await _grain.Initialize());

		_state.State.States.Should().Equal(new Single { Version = 1 });
	}

	[Fact]
	public async Task Initialize_Twice_FailsWithAlreadyInitialized()
	{
		await _grain.Initialize();

		AssertError<CivilRegistrationOrleansError.AlreadyInitialized>(await _grain.Initialize());

		_state.State.States.Should().ContainSingle();
	}

	[Fact]
	public async Task Marry_BeforeInitialize_FailsWithInvalidMaritalState()
	{
		AssertError<CivilRegistrationOrleansError.InvalidMaritalState>(
			await _grain.Marry(Guid.NewGuid())
		);

		_state.State.States.Should().BeEmpty();
	}

	[Theory]
	[InlineData(nameof(Single))]
	[InlineData(nameof(Divorced))]
	[InlineData(nameof(Widowed))]
	public async Task Marry_WhenUnmarried_BecomesMarried(string state)
	{
		await MoveToAsync(state);
		var version = CurrentState.Version;
		var spouseId = Guid.NewGuid();

		AssertOk(await _grain.Marry(spouseId));

		CurrentState.Should().Be(new Married { Version = version + 1, MarryWith = spouseId });
	}

	[Theory]
	[InlineData(nameof(Married))]
	[InlineData(nameof(Deceased))]
	public Task Marry_WhenMarriedOrDeceased_FailsWithInvalidMaritalState(string state)
	{
		return AssertRefusedAsync(state, () => _grain.Marry(Guid.NewGuid()));
	}

	[Fact]
	public async Task Divorce_WhenMarried_BecomesDivorced()
	{
		await MoveToAsync(nameof(Married));

		AssertOk(await _grain.Divorce());

		CurrentState.Should().Be(new Divorced { Version = 3 });
	}

	[Theory]
	[InlineData(nameof(Single))]
	[InlineData(nameof(Divorced))]
	[InlineData(nameof(Widowed))]
	[InlineData(nameof(Deceased))]
	public Task Divorce_WhenNotMarried_FailsWithInvalidMaritalState(string state)
	{
		return AssertRefusedAsync(state, _grain.Divorce);
	}

	[Fact]
	public async Task BecomeWidowed_WhenMarried_BecomesWidowed()
	{
		await MoveToAsync(nameof(Married));

		AssertOk(await _grain.BecomeWidowed());

		CurrentState.Should().Be(new Widowed { Version = 3 });
	}

	[Theory]
	[InlineData(nameof(Single))]
	[InlineData(nameof(Divorced))]
	[InlineData(nameof(Widowed))]
	[InlineData(nameof(Deceased))]
	public Task BecomeWidowed_WhenNotMarried_FailsWithInvalidMaritalState(string state)
	{
		return AssertRefusedAsync(state, _grain.BecomeWidowed);
	}

	[Theory]
	[InlineData(nameof(Single))]
	[InlineData(nameof(Married))]
	[InlineData(nameof(Divorced))]
	[InlineData(nameof(Widowed))]
	public async Task Decease_WhenAlive_BecomesDeceased(string state)
	{
		await MoveToAsync(state);
		var version = CurrentState.Version;

		AssertOk(await _grain.Decease());

		CurrentState.Should().Be(new Deceased { Version = version + 1 });
	}

	[Fact]
	public Task Decease_WhenDeceased_FailsWithInvalidMaritalState()
	{
		return AssertRefusedAsync(nameof(Deceased), _grain.Decease);
	}
}
