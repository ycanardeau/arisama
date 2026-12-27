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
	public async Task Handle_WhenMarried_ReturnsOnlyTheLatestState()
	{
		var name = TestDb.NewName();
		var marriage = await TestDb.SeedMarriageAsync(name);

		await using var context = TestDb.Create(name);
		var handler = new GetCurrentMaritalStatus(context);

		var result = await handler.Handle(marriage.HusbandId, CancellationToken.None);

		result
			.ValueOrThrow()
			.MaritalStatus.Should()
			.Be(
				new MaritalStatusDto.Married(
					new MarriageInformationDto(
						MarriageCertificateId: marriage.Id.Value,
						MarriedAtAge: 30,
						MarriedWithId: marriage.WifeId.Value
					)
				)
			);
	}
}
