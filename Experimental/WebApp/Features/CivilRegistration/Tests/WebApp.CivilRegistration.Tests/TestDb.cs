using Microsoft.EntityFrameworkCore;
using WebApp.CivilRegistration.Domain.MarriageCertificates.ValueObjects;
using WebApp.CivilRegistration.Infrastructure.Persistence;
using WebApp.CivilRegistration.MarriageCertificates;
using WebApp.CivilRegistration.People;

namespace WebApp.CivilRegistration.Tests;

internal sealed record SeededMarriage(
	MarriageCertificateId Id,
	PersonId HusbandId,
	PersonId WifeId,
	PersonId?[] WitnessIds
);

/// <summary>Seeds through the use cases, the only way anything is ever registered.</summary>
internal static class TestDb
{
	public static string NewName() => Guid.NewGuid().ToString();

	public static ApplicationDbContext Create(string name) =>
		new(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(name).Options);

	public static async Task<PersonId> SeedPersonAsync(
		string name,
		ApiGender gender,
		int age,
		MarriageCertificateId? parentsMarriageCertificateId = null
	)
	{
		await using var context = Create(name);
		var result = await new CreatePerson(new CivilRegistrationRegistry(context)).Handle(
			new CreatePerson.Request(
				"Somebody",
				new Age(age),
				gender,
				parentsMarriageCertificateId
			),
			CancellationToken.None
		);
		return new(result.ValueOrThrow().Id);
	}

	/// <summary>Two adults, enough for a marriage or a divorce by agreement.</summary>
	public static async Task<PersonId?[]> SeedWitnessesAsync(string name)
	{
		return
		[
			await SeedPersonAsync(name, ApiGender.Male, 60),
			await SeedPersonAsync(name, ApiGender.Female, 58),
		];
	}

	/// <summary>A husband aged 30 and a wife aged 28, and their witnesses.</summary>
	public static async Task<SeededMarriage> SeedMarriageAsync(string name)
	{
		var husbandId = await SeedPersonAsync(name, ApiGender.Male, 30);
		var wifeId = await SeedPersonAsync(name, ApiGender.Female, 28);
		var witnessIds = await SeedWitnessesAsync(name);

		await using var context = Create(name);
		var result = await new CreateMarriageCertificate(
			new CivilRegistrationRegistry(context)
		).Handle(
			new CreateMarriageCertificate.Request(husbandId, wifeId, Spouse.Husband, witnessIds),
			CancellationToken.None
		);
		return new(new(result.ValueOrThrow().Id), husbandId, wifeId, witnessIds);
	}

	/// <summary>Reads the saved status, not one that a handler's own context still tracks.</summary>
	public static async Task<MaritalStatus> GetStatusAsync(string name, PersonId id)
	{
		await using var context = Create(name);
		return (await context.People.SingleAsync(x => x.Id == id)).MaritalStatus;
	}

	public static async Task<int> CountEventsAsync(string name)
	{
		await using var context = Create(name);
		return await context.Events.CountAsync();
	}
}
