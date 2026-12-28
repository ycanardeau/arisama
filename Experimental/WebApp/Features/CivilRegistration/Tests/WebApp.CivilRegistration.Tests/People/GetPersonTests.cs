using WebApp.CivilRegistration.People;

namespace WebApp.CivilRegistration.Tests.People;

public class GetPersonTests
{
	[Fact]
	public async Task Handle_WhenPersonDoesNotExist_ReturnsNotFound()
	{
		await using var context = TestDb.Create(TestDb.NewName());
		var handler = new GetPerson(context);

		var result = await handler.Handle(PersonId.CreateVersion7(), CancellationToken.None);

		result.ErrorOrNull().Should().BeOfType<NotFound>();
	}

	[Fact]
	public async Task Handle_WhenPersonExists_ReturnsMappedPersonWithTheirOwnHistory()
	{
		var name = TestDb.NewName();
		var marriage = await TestDb.SeedMarriageAsync(name);
		await TestDb.SeedPersonAsync(name, ApiGender.Male, 40);

		await using var context = TestDb.Create(name);
		var handler = new GetPerson(context);

		var result = await handler.Handle(marriage.WifeId, CancellationToken.None);

		var person = result.ValueOrThrow().Person;
		person.Id.Should().Be(marriage.WifeId.Value);
		person.Name.Should().Be("Somebody");
		person.Age.Should().Be(28);
		person.Gender.Should().Be(ApiGender.Female);
		person
			.History.Select(x => x.GetType())
			.Should()
			.Equal(typeof(MaritalStatusDto.Single), typeof(MaritalStatusDto.Married));
		person.MaritalStatus.Should().BeSameAs(person.History[^1]);
	}
}
