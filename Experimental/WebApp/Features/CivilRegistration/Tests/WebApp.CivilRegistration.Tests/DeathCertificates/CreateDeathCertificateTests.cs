using Microsoft.EntityFrameworkCore;
using WebApp.CivilRegistration.DeathCertificates;

namespace WebApp.CivilRegistration.Tests.DeathCertificates;

public class CreateDeathCertificateTests
{
	private static async Task<
		Result<CreateDeathCertificate.Response, CreateDeathCertificate.Error>
	> HandleAsync(string name, PersonId deceasedId)
	{
		await using var context = TestDb.Create(name);
		return await new CreateDeathCertificate(context).Handle(
			new CreateDeathCertificate.Request(deceasedId),
			CancellationToken.None
		);
	}

	[Fact]
	public async Task Handle_WhenPersonDoesNotExist_ReturnsNotFound()
	{
		var result = await HandleAsync(TestDb.NewName(), PersonId.CreateVersion7());

		result.ErrorOrNull().Should().BeOfType<CreateDeathCertificate.Error.NotFound>();
	}

	[Fact]
	public async Task Handle_WhenSingle_PersistsCertificateWithoutWidowed()
	{
		var name = TestDb.NewName();
		var personId = await TestDb.SeedPersonAsync(name, new Gender.Male(), 30);

		var result = await HandleAsync(name, personId);

		await using var context = TestDb.Create(name);
		var certificate = await context.DeathCertificates.SingleAsync();
		certificate.Id.Value.Should().Be(result.ValueOrThrow().Id);
		certificate.DeceasedId.Should().Be(personId);
		certificate.WidowedId.Should().BeNull();
		(await TestDb.GetCurrentStateAsync(name, personId))
			.Should()
			.BeOfType<MaritalStatus.Deceased>();
	}

	[Fact]
	public async Task Handle_WhenMarried_WidowsTheSpouse()
	{
		var name = TestDb.NewName();
		var marriage = await TestDb.SeedMarriageAsync(name);

		var result = await HandleAsync(name, marriage.HusbandId);

		result.ErrorOrNull().Should().BeNull();
		await using var context = TestDb.Create(name);
		(await context.DeathCertificates.SingleAsync()).WidowedId.Should().Be(marriage.WifeId);
		(await TestDb.GetCurrentStateAsync(name, marriage.HusbandId))
			.Should()
			.BeOfType<MaritalStatus.Deceased>();
		(await TestDb.GetCurrentStateAsync(name, marriage.WifeId))
			.Should()
			.BeOfType<MaritalStatus.Widowed>();
	}

	[Fact]
	public async Task Handle_WhenAlreadyDeceased_ReturnsInvalidMaritalStateAndSavesNothing()
	{
		var name = TestDb.NewName();
		var personId = await TestDb.SeedPersonAsync(name, new Gender.Male(), 30);
		(await HandleAsync(name, personId)).ErrorOrNull().Should().BeNull();

		var result = await HandleAsync(name, personId);

		result.ErrorOrNull().Should().BeOfType<CreateDeathCertificate.Error.InvalidMaritalState>();
		await using var context = TestDb.Create(name);
		(await context.DeathCertificates.CountAsync()).Should().Be(1);
	}
}
