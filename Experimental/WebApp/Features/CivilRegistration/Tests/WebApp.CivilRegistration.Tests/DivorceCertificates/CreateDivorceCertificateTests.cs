using Microsoft.EntityFrameworkCore;
using WebApp.CivilRegistration.DivorceCertificates;
using WebApp.CivilRegistration.Domain.MarriageCertificates.ValueObjects;

namespace WebApp.CivilRegistration.Tests.DivorceCertificates;

public class CreateDivorceCertificateTests
{
	private static async Task<
		Result<CreateDivorceCertificate.Response, CreateDivorceCertificate.Error>
	> HandleAsync(string name, MarriageCertificateId marriageCertificateId)
	{
		await using var context = TestDb.Create(name);
		return await new CreateDivorceCertificate(context).Handle(
			new CreateDivorceCertificate.Request(marriageCertificateId),
			CancellationToken.None
		);
	}

	[Fact]
	public async Task Handle_WhenMarriageCertificateDoesNotExist_ReturnsNotFound()
	{
		var result = await HandleAsync(TestDb.NewName(), MarriageCertificateId.CreateVersion7());

		result.ErrorOrNull().Should().BeOfType<CreateDivorceCertificate.Error.NotFound>();
	}

	[Fact]
	public async Task Handle_WhenMarried_PersistsCertificateAndDivorcesBoth()
	{
		var name = TestDb.NewName();
		var marriage = await TestDb.SeedMarriageAsync(name);

		var result = await HandleAsync(name, marriage.Id);

		await using var context = TestDb.Create(name);
		var certificate = await context.DivorceCertificates.SingleAsync();
		certificate.Id.Value.Should().Be(result.ValueOrThrow().Id);
		certificate.MarriageCertificateId.Should().Be(marriage.Id);
		(await TestDb.GetCurrentStateAsync(name, marriage.HusbandId))
			.Should()
			.BeOfType<MaritalStatus.Divorced>();
		(await TestDb.GetCurrentStateAsync(name, marriage.WifeId))
			.Should()
			.BeOfType<MaritalStatus.Divorced>();
	}

	[Fact]
	public async Task Handle_WhenAlreadyDivorced_ReturnsInvalidMaritalStateAndSavesNothing()
	{
		var name = TestDb.NewName();
		var marriage = await TestDb.SeedMarriageAsync(name);
		(await HandleAsync(name, marriage.Id)).ErrorOrNull().Should().BeNull();

		var result = await HandleAsync(name, marriage.Id);

		result
			.ErrorOrNull()
			.Should()
			.BeOfType<CreateDivorceCertificate.Error.InvalidMaritalState>();
		await using var context = TestDb.Create(name);
		(await context.DivorceCertificates.CountAsync()).Should().Be(1);
	}
}
