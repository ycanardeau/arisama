using WebApp.CivilRegistration.Domain.MarriageCertificates.Errors;
using WebApp.CivilRegistration.Domain.MarriageCertificates.ValueObjects;
using WebApp.CivilRegistration.Infrastructure.Persistence;
using WebApp.CivilRegistration.MarriageCertificates;
using WebApp.CivilRegistration.People;

namespace WebApp.CivilRegistration.Tests.MarriageCertificates;

public class CreateMarriageCertificateTests
{
	private static async Task<
		Result<CreateMarriageCertificate.Response, CreateMarriageCertificate.Error>
	> HandleAsync(string name, CreateMarriageCertificate.Request request)
	{
		await using var context = TestDb.Create(name);
		return await new CreateMarriageCertificate(new CivilRegistrationRegistry(context)).Handle(
			request,
			CancellationToken.None
		);
	}

	private static CreateMarriageCertificate.Request Marry(
		PersonId husbandId,
		PersonId wifeId,
		params PersonId?[] witnessIds
	)
	{
		return new(husbandId, wifeId, Spouse.Husband, witnessIds);
	}

	[Fact]
	public async Task Handle_WithEligibleCouple_MarriesBoth()
	{
		var name = TestDb.NewName();
		var husbandId = await TestDb.SeedPersonAsync(name, ApiGender.Male, 30);
		var wifeId = await TestDb.SeedPersonAsync(name, ApiGender.Female, 28);

		var witnessIds = await TestDb.SeedWitnessesAsync(name);

		var result = await HandleAsync(name, Marry(husbandId, wifeId, witnessIds));

		var id = new MarriageCertificateId(result.ValueOrThrow().Id);
		(await TestDb.GetStatusAsync(name, husbandId))
			.Should()
			.Be(new MaritalStatus.Married(id, wifeId));
		(await TestDb.GetStatusAsync(name, wifeId))
			.Should()
			.Be(new MaritalStatus.Married(id, husbandId));
	}

	[Fact]
	public async Task Handle_WhenOneDoesNotExist_ReturnsNotFound()
	{
		var name = TestDb.NewName();
		var husbandId = await TestDb.SeedPersonAsync(name, ApiGender.Male, 30);
		var wifeId = await TestDb.SeedPersonAsync(name, ApiGender.Female, 28);

		(await HandleAsync(name, Marry(husbandId, PersonId.CreateVersion7())))
			.ErrorOrNull()
			.Should()
			.BeOfType<CreateMarriageCertificate.Error.NotFound>();
		(await HandleAsync(name, Marry(PersonId.CreateVersion7(), wifeId)))
			.ErrorOrNull()
			.Should()
			.BeOfType<CreateMarriageCertificate.Error.NotFound>();
	}

	[Theory]
	[InlineData(17, 28)]
	[InlineData(30, 15)]
	public async Task Handle_WhenOneIsUnderage_ReturnsTheReasonAndSavesNothing(
		int husbandAge,
		int wifeAge
	)
	{
		var name = TestDb.NewName();
		var husbandId = await TestDb.SeedPersonAsync(name, ApiGender.Male, husbandAge);
		var wifeId = await TestDb.SeedPersonAsync(name, ApiGender.Female, wifeAge);

		var result = await HandleAsync(name, Marry(husbandId, wifeId));

		result
			.ErrorOrNull()
			.Should()
			.Be(new CreateMarriageCertificate.Error.Marriage(new MarriageError.NotMarriageable()));
		(await TestDb.CountEventsAsync(name)).Should().Be(2);
		(await TestDb.GetStatusAsync(name, husbandId)).Should().Be(new MaritalStatus.Single());
		(await TestDb.GetStatusAsync(name, wifeId)).Should().Be(new MaritalStatus.Single());
	}

	[Fact]
	public async Task Handle_WithMissingItems_ReportsEach()
	{
		var request = Marry(PersonId.CreateVersion7(), PersonId.CreateVersion7());

		var result = await HandleAsync(
			TestDb.NewName(),
			request with
			{
				SurnameOf = null,
				WitnessIds = [PersonId.CreateVersion7(), null],
			}
		);

		result
			.ErrorOrNull()
			.Should()
			.BeOfType<CreateMarriageCertificate.Error.InvalidItems>()
			.Which.ItemErrors.Keys.Should()
			.BeEquivalentTo("surnameOf", "witnessIds[1]");
	}

	[Fact]
	public async Task Handle_WithTooFewWitnesses_ReportsTheWitnesses()
	{
		var name = TestDb.NewName();
		var husbandId = await TestDb.SeedPersonAsync(name, ApiGender.Male, 30);
		var wifeId = await TestDb.SeedPersonAsync(name, ApiGender.Female, 28);

		var result = await HandleAsync(name, Marry(husbandId, wifeId));

		result
			.ErrorOrNull()
			.Should()
			.BeOfType<CreateMarriageCertificate.Error.Marriage>()
			.Which.ItemErrors.Should()
			.ContainKey("witnessIds")
			.WhoseValue.Should()
			.Equal("At least 2 witnesses are required.");
	}

	[Fact]
	public async Task Handle_WithIneligibleWitnesses_ReportsEach()
	{
		var name = TestDb.NewName();
		var husbandId = await TestDb.SeedPersonAsync(name, ApiGender.Male, 30);
		var wifeId = await TestDb.SeedPersonAsync(name, ApiGender.Female, 28);
		var minorId = await TestDb.SeedPersonAsync(name, ApiGender.Male, 17);
		var adultId = await TestDb.SeedPersonAsync(name, ApiGender.Male, 18);

		var result = await HandleAsync(
			name,
			Marry(husbandId, wifeId, adultId, minorId, adultId, wifeId)
		);

		result
			.ErrorOrNull()
			.Should()
			.BeOfType<CreateMarriageCertificate.Error.Marriage>()
			.Which.ItemErrors.Should()
			.BeEquivalentTo(
				new Dictionary<string, string[]>
				{
					["witnessIds[1]"] = ["A witness must be 18 or older."],
					["witnessIds[2]"] = ["Already a witness."],
					["witnessIds[3]"] = ["One of the couple cannot be a witness."],
				}
			);
	}

	[Fact]
	public async Task Handle_WhenAWitnessDoesNotExist_ReturnsNotFound()
	{
		var name = TestDb.NewName();
		var husbandId = await TestDb.SeedPersonAsync(name, ApiGender.Male, 30);
		var wifeId = await TestDb.SeedPersonAsync(name, ApiGender.Female, 28);

		var result = await HandleAsync(
			name,
			Marry(husbandId, wifeId, husbandId, PersonId.CreateVersion7())
		);

		result.ErrorOrNull().Should().BeOfType<CreateMarriageCertificate.Error.NotFound>();
	}
}
