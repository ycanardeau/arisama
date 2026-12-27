using Microsoft.EntityFrameworkCore;
using WebApp.CivilRegistration.Domain.MarriageCertificates.ValueObjects;
using WebApp.CivilRegistration.Infrastructure.Persistence;

namespace WebApp.CivilRegistration.Tests;

internal sealed record SeededMarriage(
	MarriageCertificateId Id,
	PersonId HusbandId,
	PersonId WifeId
);

internal static class TestDb
{
	public static string NewName() => Guid.NewGuid().ToString();

	public static ApplicationDbContext Create(string name) =>
		new(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(name).Options);

	public static async Task<PersonId> SeedPersonAsync(string name, Gender gender, int age)
	{
		await using var context = Create(name);
		var person = Person.Create(new Age(age), gender);
		context.People.Add(person);
		await context.SaveChangesAsync();
		return person.Id;
	}

	/// <summary>A husband aged 30 and a wife aged 28.</summary>
	public static async Task<SeededMarriage> SeedMarriageAsync(string name)
	{
		await using var context = Create(name);
		var marriage = TestCertificates.Marry(TestPeople.Male(30), TestPeople.Female(28));
		context.MarriageCertificates.Add(marriage);
		await context.SaveChangesAsync();
		return new(Id: marriage.Id, HusbandId: marriage.Husband.Id, WifeId: marriage.Wife.Id);
	}

	/// <summary>Reads the saved state, not one that a handler's own context still tracks.</summary>
	public static async Task<MaritalStatus> GetCurrentStateAsync(string name, PersonId id)
	{
		await using var context = Create(name);
		var person = await context
			.People.Include(x => x.MaritalStateMachine)
			.SingleAsync(x => x.Id == id);
		return person.MaritalStateMachine.CurrentState;
	}
}
