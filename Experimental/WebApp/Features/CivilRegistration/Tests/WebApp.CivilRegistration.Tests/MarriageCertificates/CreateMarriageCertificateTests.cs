using Microsoft.EntityFrameworkCore;
using WebApp.CivilRegistration.MarriageCertificates;

namespace WebApp.CivilRegistration.Tests.MarriageCertificates;

public class CreateMarriageCertificateTests
{
	private static async Task<PersonId> SeedPersonAsync(string dbName, Gender gender, int age)
	{
		await using var context = TestDb.Create(dbName);
		var person = Person.Create(new Age(age), gender);
		context.People.Add(person);
		await context.SaveChangesAsync();
		return person.Id;
	}

	[Fact]
	public async Task Handle_WhenHusbandDoesNotExist_ReturnsNotFound()
	{
		var name = TestDb.NewName();
		var wifeId = await SeedPersonAsync(name, new Gender.Female(), 28);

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
		var husbandId = await SeedPersonAsync(name, new Gender.Male(), 30);
		var wifeId = await SeedPersonAsync(name, new Gender.Female(), 28);

		await using var context = TestDb.Create(name);
		var handler = new CreateMarriageCertificate(context);

		var result = await handler.Handle(
			new CreateMarriageCertificate.Request(husbandId, wifeId),
			CancellationToken.None
		);

		result.ErrorOrNull().Should().BeNull();
		(await context.MarriageCertificates.CountAsync()).Should().Be(1);
	}
}
