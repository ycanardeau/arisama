using Microsoft.EntityFrameworkCore;
using WebApp.CivilRegistration.Domain.MarriageCertificates.Errors;
using WebApp.CivilRegistration.MarriageCertificates;

namespace WebApp.CivilRegistration.Tests.MarriageCertificates;

public class CreateMarriageCertificateTests
{
	[Fact]
	public async Task Handle_WhenHusbandDoesNotExist_ReturnsNotFound()
	{
		var name = TestDb.NewName();
		var wifeId = await TestDb.SeedPersonAsync(name, new Gender.Female(), 28);

		await using var context = TestDb.Create(name);
		var handler = new CreateMarriageCertificate(context);

		var result = await handler.Handle(
			new CreateMarriageCertificate.Request(
				HusbandId: PersonId.CreateVersion7(),
				WifeId: wifeId
			),
			CancellationToken.None
		);

		result.ErrorOrNull().Should().BeOfType<CreateMarriageCertificate.Error.NotFound>();
	}

	[Fact]
	public async Task Handle_WithEligibleCouple_PersistsCertificate()
	{
		var name = TestDb.NewName();
		var husbandId = await TestDb.SeedPersonAsync(name, new Gender.Male(), 30);
		var wifeId = await TestDb.SeedPersonAsync(name, new Gender.Female(), 28);

		await using var context = TestDb.Create(name);
		var handler = new CreateMarriageCertificate(context);

		var result = await handler.Handle(
			new CreateMarriageCertificate.Request(husbandId, wifeId),
			CancellationToken.None
		);

		result.ErrorOrNull().Should().BeNull();
		(await context.MarriageCertificates.CountAsync()).Should().Be(1);
		(await TestDb.GetCurrentStateAsync(name, husbandId))
			.Should()
			.BeOfType<MaritalStatus.Married>();
		(await TestDb.GetCurrentStateAsync(name, wifeId))
			.Should()
			.BeOfType<MaritalStatus.Married>();
	}

	[Fact]
	public async Task Handle_WhenWifeDoesNotExist_ReturnsNotFound()
	{
		var name = TestDb.NewName();
		var husbandId = await TestDb.SeedPersonAsync(name, new Gender.Male(), 30);

		await using var context = TestDb.Create(name);
		var handler = new CreateMarriageCertificate(context);

		var result = await handler.Handle(
			new CreateMarriageCertificate.Request(husbandId, WifeId: PersonId.CreateVersion7()),
			CancellationToken.None
		);

		result.ErrorOrNull().Should().BeOfType<CreateMarriageCertificate.Error.NotFound>();
	}

	[Theory]
	[InlineData(17, 28)]
	[InlineData(30, 15)]
	public async Task Handle_WhenOneIsUnderage_ReturnsTheReasonAndSavesNothing(
		int husbandAge,
		int wifeAge
	)
	{
		var name = TestDb.NewName();
		var husbandId = await TestDb.SeedPersonAsync(name, new Gender.Male(), husbandAge);
		var wifeId = await TestDb.SeedPersonAsync(name, new Gender.Female(), wifeAge);

		await using var context = TestDb.Create(name);
		var handler = new CreateMarriageCertificate(context);

		var result = await handler.Handle(
			new CreateMarriageCertificate.Request(husbandId, wifeId),
			CancellationToken.None
		);

		result
			.ErrorOrNull()
			.Should()
			.Be(new CreateMarriageCertificate.Error.Marriage(new MarriageError.NotMarriageable()));
		(await context.MarriageCertificates.CountAsync()).Should().Be(0);
		(await TestDb.GetCurrentStateAsync(name, husbandId))
			.Should()
			.BeOfType<MaritalStatus.Single>();
		(await TestDb.GetCurrentStateAsync(name, wifeId)).Should().BeOfType<MaritalStatus.Single>();
	}
}
