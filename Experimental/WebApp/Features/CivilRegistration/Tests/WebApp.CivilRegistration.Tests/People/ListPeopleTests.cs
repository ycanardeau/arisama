using WebApp.CivilRegistration.People;

namespace WebApp.CivilRegistration.Tests.People;

public class ListPeopleTests
{
	[Fact]
	public async Task Handle_WhenThereIsNobody_ReturnsAnEmptyList()
	{
		await using var context = TestDb.Create(TestDb.NewName());

		var response = await new ListPeople(context).Handle(CancellationToken.None);

		response.People.Should().BeEmpty();
	}

	[Fact]
	public async Task Handle_ReturnsEveryoneInTheOrderOfRegistration()
	{
		var name = TestDb.NewName();
		var marriage = await TestDb.SeedMarriageAsync(name);
		var singleId = await TestDb.SeedPersonAsync(name, ApiGender.Male, 40);

		await using var context = TestDb.Create(name);

		var response = await new ListPeople(context).Handle(CancellationToken.None);

		response
			.People.Select(x => (x.Id, x.Gender, x.Age, x.History.Length))
			.Should()
			.Equal(
				(marriage.HusbandId.Value, ApiGender.Male, 30, 2),
				(marriage.WifeId.Value, ApiGender.Female, 28, 2),
				(marriage.WitnessIds[0]!.Value.Value, ApiGender.Male, 60, 1),
				(marriage.WitnessIds[1]!.Value.Value, ApiGender.Female, 58, 1),
				(singleId.Value, ApiGender.Male, 40, 1)
			);
	}
}
