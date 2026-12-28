using WebApp.CivilRegistration.DeathCertificates;
using WebApp.CivilRegistration.Domain.DeathCertificates.Errors;
using WebApp.CivilRegistration.Infrastructure.Persistence;
using WebApp.CivilRegistration.People;

namespace WebApp.CivilRegistration.Tests.DeathCertificates;

public class CreateDeathCertificateTests
{
	private static async Task<
		Result<CreateDeathCertificate.Response, CreateDeathCertificate.Error>
	> HandleAsync(string name, CreateDeathCertificate.Request request)
	{
		await using var context = TestDb.Create(name);
		return await new CreateDeathCertificate(
			new CivilRegistrationRegistry(context),
			TestTime.Instance
		).Handle(request, CancellationToken.None);
	}

	private static CreateDeathCertificate.Request Die(PersonId id)
	{
		return new(id, TestTime.Today, "Tokyo");
	}

	[Fact]
	public async Task Handle_WhenPersonDoesNotExist_ReturnsNotFound()
	{
		var result = await HandleAsync(TestDb.NewName(), Die(PersonId.CreateVersion7()));

		result.ErrorOrNull().Should().BeOfType<CreateDeathCertificate.Error.NotFound>();
	}

	[Fact]
	public async Task Handle_WhenSingle_ChangesOnlyTheDeceased()
	{
		var name = TestDb.NewName();
		var personId = await TestDb.SeedPersonAsync(name, ApiGender.Male, 30);

		var result = await HandleAsync(name, Die(personId));

		result.ErrorOrNull().Should().BeNull();
		(await TestDb.GetStatusAsync(name, personId)).Should().Be(new MaritalStatus.Deceased());
		(await TestDb.CountEventsAsync(name)).Should().Be(2);
	}

	[Fact]
	public async Task Handle_WhenMarried_WidowsTheSpouse()
	{
		var name = TestDb.NewName();
		var marriage = await TestDb.SeedMarriageAsync(name);

		var result = await HandleAsync(name, Die(marriage.HusbandId));

		result.ErrorOrNull().Should().BeNull();
		(await TestDb.GetStatusAsync(name, marriage.HusbandId))
			.Should()
			.Be(new MaritalStatus.Deceased());
		(await TestDb.GetStatusAsync(name, marriage.WifeId))
			.Should()
			.Be(new MaritalStatus.Widowed());
	}

	[Fact]
	public async Task Handle_WhenAlreadyDeceased_ReturnsInvalidMaritalStateAndSavesNothing()
	{
		var name = TestDb.NewName();
		var personId = await TestDb.SeedPersonAsync(name, ApiGender.Male, 30);
		(await HandleAsync(name, Die(personId))).ErrorOrNull().Should().BeNull();

		var result = await HandleAsync(name, Die(personId));

		result
			.ErrorOrNull()
			.Should()
			.Be(new CreateDeathCertificate.Error.Death(new DeathError.InvalidMaritalState()));
		(await TestDb.CountEventsAsync(name)).Should().Be(2);
	}

	[Fact]
	public async Task Handle_WithMissingItems_ReportsEach()
	{
		var result = await HandleAsync(
			TestDb.NewName(),
			new(PersonId.CreateVersion7(), null, null)
		);

		result
			.ErrorOrNull()
			.Should()
			.BeOfType<CreateDeathCertificate.Error.InvalidItems>()
			.Which.ItemErrors.Keys.Should()
			.BeEquivalentTo("diedOn", "place");
	}

	[Fact]
	public async Task Handle_InTheFuture_ReportsTheDate()
	{
		var name = TestDb.NewName();
		var personId = await TestDb.SeedPersonAsync(name, ApiGender.Male, 30);

		var result = await HandleAsync(
			name,
			Die(personId) with
			{
				DiedOn = TestTime.Today.AddDays(1),
			}
		);

		result
			.ErrorOrNull()
			.Should()
			.BeOfType<CreateDeathCertificate.Error.Death>()
			.Which.ItemErrors.Keys.Should()
			.BeEquivalentTo("diedOn");
	}
}
