using Microsoft.EntityFrameworkCore;
using WebApp.CivilRegistration.People;

namespace WebApp.CivilRegistration.Tests.People;

public class CreatePersonTests
{
	[Fact]
	public async Task Handle_WithFemale_PersistsFemale()
	{
		await using var context = TestDb.Create(TestDb.NewName());

		await new CreatePerson(context).Handle(
			new CreatePerson.Request(Age: new Age(28), Gender: ApiGender.Female),
			CancellationToken.None
		);

		(await context.People.SingleAsync()).Gender.Should().BeOfType<Gender.Female>();
	}

	[Fact]
	public async Task Handle_PersistsPersonAsSingle_AndReturnsId()
	{
		var name = TestDb.NewName();

		Guid id;
		await using (var context = TestDb.Create(name))
		{
			var handler = new CreatePerson(context);

			var response = await handler.Handle(
				new CreatePerson.Request(Age: new Age(30), Gender: ApiGender.Male),
				CancellationToken.None
			);

			id = response.Id;
			id.Should().NotBeEmpty();
		}

		await using (var context = TestDb.Create(name))
		{
			var person = await context
				.People.Include(x => x.MaritalStateMachine)
				.SingleAsync(x => x.Id == new PersonId(id));

			person.Gender.Should().BeOfType<Gender.Male>();
			person.Age.Value.Should().Be(30);
			person.MaritalStateMachine.CurrentState.Should().BeOfType<MaritalStatus.Single>();
		}
	}
}
