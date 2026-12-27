namespace WebApp.CivilRegistration.Tests;

public class ApplicationDbContextTests
{
	[Fact]
	public async Task SaveChangesAsync_ClearsDomainEvents()
	{
		await using var context = TestDb.Create(TestDb.NewName());
		var person = TestPeople.Male(30);
		context.People.Add(person);
		person.MaritalStateMachine.DomainEvents.Should().NotBeEmpty();

		await context.SaveChangesAsync();

		person.MaritalStateMachine.DomainEvents.Should().BeEmpty();
	}
}
