using Microsoft.EntityFrameworkCore;
using WebApp.CivilRegistration.DivorceCertificates;
using WebApp.CivilRegistration.Domain.DivorceCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.MarriageCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.Registrations;
using WebApp.CivilRegistration.Infrastructure.Persistence;
using WebApp.CivilRegistration.People;

namespace WebApp.CivilRegistration.Tests.Persistence;

public class CivilRegistrationRegistryTests
{
	// That nothing at all is saved is up to the transaction, which the in-memory database lacks.
	[Fact]
	public async Task SaveAsync_WhenSomeoneHasMarriedMeanwhile_IsRefused()
	{
		var name = TestDb.NewName();
		var husbandId = await TestDb.SeedPersonAsync(name, ApiGender.Male, 30);
		PersonId[] wifeIds =
		[
			await TestDb.SeedPersonAsync(name, ApiGender.Female, 28),
			await TestDb.SeedPersonAsync(name, ApiGender.Female, 25),
		];
		PersonId[] witnessIds = [.. (await TestDb.SeedWitnessesAsync(name)).Select(x => x!.Value)];
		await using var firstContext = TestDb.Create(name);
		await using var secondContext = TestDb.Create(name);
		var first = new CivilRegistrationRegistry(firstContext);
		var second = new CivilRegistrationRegistry(secondContext);
		var firstPeople = await first.FindPeopleAsync(
			[husbandId, wifeIds[0], .. witnessIds],
			default
		);
		var secondPeople = await second.FindPeopleAsync(
			[husbandId, wifeIds[1], .. witnessIds],
			default
		);
		CivilRegistrationCommand.RegisterMarriage Marry(PersonId wifeId) =>
			new(
				MarriageCertificateId.CreateVersion7(),
				husbandId,
				wifeId,
				Spouse.Husband,
				[.. witnessIds]
			);

		var firstResult = await first.SaveAsync(
			CivilRegistrationDecider.Decide(Marry(wifeIds[0]), firstPeople!).ValueOrThrow(),
			firstPeople!,
			default
		);
		var secondResult = await second.SaveAsync(
			CivilRegistrationDecider.Decide(Marry(wifeIds[1]), secondPeople!).ValueOrThrow(),
			secondPeople!,
			default
		);

		firstResult.ErrorOrNull().Should().BeNull();
		secondResult.ErrorOrNull().Should().Be(new ChangedMeanwhile());
		(await TestDb.GetStatusAsync(name, husbandId))
			.Should()
			.BeOfType<MaritalStatus.Married>()
			.Which.SpouseId.Should()
			.Be(wifeIds[0]);
		(await TestDb.GetStatusAsync(name, wifeIds[1])).Should().Be(new MaritalStatus.Single());
	}

	// The child does not change the parents, but a divorce decided without the child is wrong.
	[Fact]
	public async Task SaveAsync_WhenAChildWasAddedMeanwhile_RefusesTheDivorce()
	{
		var name = TestDb.NewName();
		var marriage = await TestDb.SeedMarriageAsync(name);
		await using var context = TestDb.Create(name);
		var registry = new CivilRegistrationRegistry(context);
		var couple = await registry.FindPeopleAsync([marriage.HusbandId, marriage.WifeId], default);
		await TestDb.SeedPersonAsync(name, ApiGender.Male, 0, marriage.Id);

		var result = await registry.SaveAsync(
			CivilRegistrationDecider
				.Decide(
					new CivilRegistrationCommand.RegisterDivorce(
						DivorceCertificateId.CreateVersion7(),
						marriage.Id,
						marriage.HusbandId,
						marriage.WifeId,
						new RequestedDivorceGround.Judgment(TestTime.Today),
						[],
						TestTime.Today
					),
					couple!
				)
				.ValueOrThrow(),
			couple!,
			default
		);

		result.ErrorOrNull().Should().Be(new ChangedMeanwhile());
	}

	[Fact]
	public async Task SavedEvents_LeadToTheSavedPeople()
	{
		var name = TestDb.NewName();
		var marriage = await TestDb.SeedMarriageAsync(name);
		var childId = await TestDb.SeedPersonAsync(name, ApiGender.Female, 3, marriage.Id);
		await using (var context = TestDb.Create(name))
		{
			var result = await new CreateDivorceCertificate(
				new CivilRegistrationRegistry(context),
				TestTime.Instance
			).Handle(
				new CreateDivorceCertificate.Request(
					marriage.Id,
					ApiDivorceGround.Agreement,
					marriage.WitnessIds,
					null,
					[new(childId, CustodyHolder.Both)]
				),
				default
			);
			result.ErrorOrNull().Should().BeNull();
		}

		await using var savedContext = TestDb.Create(name);
		var people = await savedContext.People.ToListAsync();
		var events = await savedContext.Events.OrderBy(x => x.Sequence).ToListAsync();

		events
			.Select(x => x.Event)
			.Aggregate(CivilRegistrationDecider.InitialState, CivilRegistrationDecider.Evolve)
			.Values.Should()
			.BeEquivalentTo(people.Select(x => x.ToPerson()), x => x.ComparingByValue<Person>());
	}
}
