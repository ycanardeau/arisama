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
	public async Task Handle_WhenPersonExists_ReturnsMappedPerson()
	{
		var name = TestDb.NewName();

		PersonId id;
		await using (var context = TestDb.Create(name))
		{
			var person = Person.Create(new Age(28), new Gender.Female());
			context.People.Add(person);
			await context.SaveChangesAsync();
			id = person.Id;
		}

		await using (var context = TestDb.Create(name))
		{
			var handler = new GetPerson(context);

			var result = await handler.Handle(id, CancellationToken.None);

			result.ErrorOrNull().Should().BeNull();
			var person = result.ValueOrThrow().Person;
			person.Id.Should().Be(id.Value);
			person.Age.Should().Be(28);
			person.Gender.Should().Be(ApiGender.Female);
		}
	}
}
