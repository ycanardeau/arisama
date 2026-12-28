using Microsoft.EntityFrameworkCore;
using WebApp.CivilRegistration.DeathCertificates;
using WebApp.CivilRegistration.Domain.MarriageCertificates.ValueObjects;
using WebApp.CivilRegistration.Infrastructure.Persistence;
using WebApp.CivilRegistration.People;

namespace WebApp.CivilRegistration.Tests.People;

public class CreatePersonTests
{
	private static async Task<Result<CreatePerson.Response, CreatePerson.Error>> HandleAsync(
		string name,
		CreatePerson.Request request
	)
	{
		await using var context = TestDb.Create(name);
		return await new CreatePerson(new CivilRegistrationRegistry(context)).Handle(
			request,
			CancellationToken.None
		);
	}

	private static CreatePerson.Request ChildOf(MarriageCertificateId id)
	{
		return new("Jiro", new Age(0), ApiGender.Male, id);
	}

	[Fact]
	public async Task Handle_PersistsPersonAsSingle_AndReturnsId()
	{
		var name = TestDb.NewName();

		var result = await HandleAsync(name, new(" Hanako ", new Age(28), ApiGender.Female, null));

		await using var context = TestDb.Create(name);
		(await context.People.SingleAsync())
			.ToPerson()
			.Should()
			.Be(
				new Person(
					new(result.ValueOrThrow().Id),
					"Hanako",
					new(28),
					new Gender.Female(),
					null,
					new MaritalStatus.Single()
				)
			);
	}

	[Fact]
	public async Task Handle_WithNothing_ReportsEveryItem()
	{
		var result = await HandleAsync(TestDb.NewName(), new(null, null, null, null));

		result
			.ErrorOrNull()
			.Should()
			.BeOfType<CreatePerson.Error.InvalidItems>()
			.Which.ItemErrors.Keys.Should()
			.BeEquivalentTo("name", "age", "gender");
	}

	[Fact]
	public async Task Handle_WithInvalidItems_ReportsEach()
	{
		var result = await HandleAsync(
			TestDb.NewName(),
			new(new string('a', 201), new Age(-1), (ApiGender)3, null)
		);

		result
			.ErrorOrNull()
			.Should()
			.BeOfType<CreatePerson.Error.InvalidItems>()
			.Which.ItemErrors.Keys.Should()
			.BeEquivalentTo("name", "age", "gender");
	}

	[Fact]
	public async Task Handle_WithAChild_PersistsTheParentsMarriage()
	{
		var name = TestDb.NewName();
		var marriage = await TestDb.SeedMarriageAsync(name);

		var result = await HandleAsync(name, ChildOf(marriage.Id));

		await using var context = TestDb.Create(name);
		var childId = new PersonId(result.ValueOrThrow().Id);
		(await context.People.SingleAsync(x => x.Id == childId))
			.ParentsMarriageCertificateId.Should()
			.Be(marriage.Id);
	}

	[Fact]
	public async Task Handle_WithAnUnknownMarriage_ReturnsNotFound()
	{
		var result = await HandleAsync(
			TestDb.NewName(),
			ChildOf(MarriageCertificateId.CreateVersion7())
		);

		result.ErrorOrNull().Should().BeOfType<CreatePerson.Error.NotFound>();
	}

	[Fact]
	public async Task Handle_WhenAParentIsDeceased_ReturnsInvalidMaritalState()
	{
		var name = TestDb.NewName();
		var marriage = await TestDb.SeedMarriageAsync(name);
		await using (var context = TestDb.Create(name))
		{
			var death = await new CreateDeathCertificate(
				new CivilRegistrationRegistry(context),
				TestTime.Instance
			).Handle(new(marriage.HusbandId, TestTime.Today, "Tokyo"), CancellationToken.None);
			death.ErrorOrNull().Should().BeNull();
		}

		var result = await HandleAsync(name, ChildOf(marriage.Id));

		result.ErrorOrNull().Should().BeOfType<CreatePerson.Error.InvalidMaritalState>();
	}
}
