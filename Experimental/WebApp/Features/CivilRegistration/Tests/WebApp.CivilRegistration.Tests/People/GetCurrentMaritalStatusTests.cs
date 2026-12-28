using WebApp.CivilRegistration.Domain.MarriageCertificates.ValueObjects;
using WebApp.CivilRegistration.People;

namespace WebApp.CivilRegistration.Tests.People;

public class GetCurrentMaritalStatusTests
{
	[Fact]
	public async Task Handle_WhenPersonDoesNotExist_ReturnsNotFound()
	{
		await using var context = TestDb.Create(TestDb.NewName());
		var handler = new GetCurrentMaritalStatus(context);

		var result = await handler.Handle(PersonId.CreateVersion7(), CancellationToken.None);

		result.ErrorOrNull().Should().BeOfType<NotFound>();
	}

	[Fact]
	public async Task Handle_WhenMarried_ReturnsOnlyTheLatestStatus()
	{
		var name = TestDb.NewName();
		var marriage = await TestDb.SeedMarriageAsync(name);

		await using var context = TestDb.Create(name);
		var handler = new GetCurrentMaritalStatus(context);

		var result = await handler.Handle(marriage.HusbandId, CancellationToken.None);

		result
			.ValueOrThrow()
			.MaritalStatus.Should()
			.BeOfType<MaritalStatusDto.Married>()
			.Which.Should()
			.BeEquivalentTo(
				new
				{
					MarriageCertificateId = marriage.Id.Value,
					AtAge = 30,
					SpouseId = marriage.WifeId.Value,
					SurnameOf = Spouse.Husband,
				}
			);
	}
}
