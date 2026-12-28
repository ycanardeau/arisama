using WebApp.CivilRegistration.DivorceCertificates;
using WebApp.CivilRegistration.Domain.DivorceCertificates.Errors;
using WebApp.CivilRegistration.Domain.DivorceCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.MarriageCertificates.ValueObjects;
using WebApp.CivilRegistration.Infrastructure.Persistence;
using WebApp.CivilRegistration.People;

namespace WebApp.CivilRegistration.Tests.DivorceCertificates;

public class CreateDivorceCertificateTests
{
	private static async Task<
		Result<CreateDivorceCertificate.Response, CreateDivorceCertificate.Error>
	> HandleAsync(string name, CreateDivorceCertificate.Request request)
	{
		await using var context = TestDb.Create(name);
		return await new CreateDivorceCertificate(
			new CivilRegistrationRegistry(context),
			TestTime.Instance
		).Handle(request, CancellationToken.None);
	}

	private static CreateDivorceCertificate.Request Agree(
		MarriageCertificateId id,
		params PersonId?[] witnessIds
	)
	{
		return new(id, ApiDivorceGround.Agreement, witnessIds, null, null);
	}

	private static CreateDivorceCertificate.Request Judge(MarriageCertificateId id)
	{
		return new(id, ApiDivorceGround.Judgment, null, TestTime.Today, null);
	}

	[Fact]
	public async Task Handle_WhenMarriageCertificateDoesNotExist_ReturnsNotFound()
	{
		var result = await HandleAsync(
			TestDb.NewName(),
			Agree(MarriageCertificateId.CreateVersion7())
		);

		result.ErrorOrNull().Should().BeOfType<CreateDivorceCertificate.Error.NotFound>();
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task Handle_WhenMarried_DivorcesBoth(bool isJudgment)
	{
		var name = TestDb.NewName();
		var marriage = await TestDb.SeedMarriageAsync(name);

		var result = await HandleAsync(
			name,
			isJudgment ? Judge(marriage.Id) : Agree(marriage.Id, marriage.WitnessIds)
		);

		result.ErrorOrNull().Should().BeNull();
		(await TestDb.GetStatusAsync(name, marriage.HusbandId))
			.Should()
			.Be(new MaritalStatus.Divorced());
		(await TestDb.GetStatusAsync(name, marriage.WifeId))
			.Should()
			.Be(new MaritalStatus.Divorced());
	}

	[Fact]
	public async Task Handle_WhenAlreadyDivorced_ReturnsInvalidMaritalStateAndSavesNothing()
	{
		var name = TestDb.NewName();
		var marriage = await TestDb.SeedMarriageAsync(name);
		(await HandleAsync(name, Agree(marriage.Id, marriage.WitnessIds)))
			.ErrorOrNull()
			.Should()
			.BeNull();

		var result = await HandleAsync(name, Agree(marriage.Id, marriage.WitnessIds));

		var error = result
			.ErrorOrNull()
			.Should()
			.BeOfType<CreateDivorceCertificate.Error.Divorce>()
			.Subject;
		error.Reason.Should().Be(new DivorceError.InvalidMaritalState());
		error.ItemErrors.Should().BeEmpty();
		(await TestDb.CountEventsAsync(name)).Should().Be(6);
	}

	[Fact]
	public async Task Handle_ReportsTheItemsThatTheGroundNeedsOrDoesNotHave()
	{
		var name = TestDb.NewName();
		var marriage = await TestDb.SeedMarriageAsync(name);
		async Task<IEnumerable<string>> GetInvalidItemsAsync(
			CreateDivorceCertificate.Request request
		) =>
			(await HandleAsync(name, request))
				.ErrorOrNull()
				.Should()
				.BeOfType<CreateDivorceCertificate.Error.InvalidItems>()
				.Which.ItemErrors.Keys;

		(await GetInvalidItemsAsync(new(marriage.Id, null, null, null, null)))
			.Should()
			.BeEquivalentTo("ground");
		(
			await GetInvalidItemsAsync(
				Judge(marriage.Id) with
				{
					Ground = ApiDivorceGround.Agreement,
				}
			)
		)
			.Should()
			.BeEquivalentTo("witnessIds", "finalizedOn");
		(
			await GetInvalidItemsAsync(
				Agree(marriage.Id, marriage.WitnessIds) with
				{
					Ground = ApiDivorceGround.Judgment,
				}
			)
		)
			.Should()
			.BeEquivalentTo("witnessIds", "finalizedOn");
	}

	[Fact]
	public async Task Handle_WithAJudgmentThatIsNotFinalYet_ReportsTheDate()
	{
		var name = TestDb.NewName();
		var marriage = await TestDb.SeedMarriageAsync(name);

		var result = await HandleAsync(
			name,
			Judge(marriage.Id) with
			{
				FinalizedOn = TestTime.Today.AddDays(1),
			}
		);

		result
			.ErrorOrNull()
			.Should()
			.BeOfType<CreateDivorceCertificate.Error.Divorce>()
			.Which.ItemErrors.Keys.Should()
			.BeEquivalentTo("finalizedOn");
	}

	[Fact]
	public async Task Handle_WithMinorChildren_ReportsEachWithoutCustody()
	{
		var name = TestDb.NewName();
		var marriage = await TestDb.SeedMarriageAsync(name);
		var firstId = await TestDb.SeedPersonAsync(name, ApiGender.Male, 8, marriage.Id);
		var secondId = await TestDb.SeedPersonAsync(name, ApiGender.Female, 5, marriage.Id);
		await TestDb.SeedPersonAsync(name, ApiGender.Male, 18, marriage.Id);
		var request = Agree(marriage.Id, marriage.WitnessIds);

		(await HandleAsync(name, request))
			.ErrorOrNull()
			.Should()
			.BeOfType<CreateDivorceCertificate.Error.Divorce>()
			.Which.ItemErrors.Keys.Should()
			.BeEquivalentTo($"custody.{firstId.Value}", $"custody.{secondId.Value}");
		(await HandleAsync(name, request with { Custody = [new(firstId, null)] }))
			.ErrorOrNull()
			.Should()
			.BeOfType<CreateDivorceCertificate.Error.InvalidItems>()
			.Which.ItemErrors.Keys.Should()
			.BeEquivalentTo($"custody.{firstId.Value}");
		(
			await HandleAsync(
				name,
				request with
				{
					Custody = [new(firstId, CustodyHolder.Both), new(secondId, CustodyHolder.Wife)],
				}
			)
		)
			.ErrorOrNull()
			.Should()
			.BeNull();
	}

	[Fact]
	public async Task Handle_WithCustodyOfTheSameChildTwice_ReportsTheChild()
	{
		var name = TestDb.NewName();
		var marriage = await TestDb.SeedMarriageAsync(name);
		var childId = await TestDb.SeedPersonAsync(name, ApiGender.Male, 8, marriage.Id);

		var result = await HandleAsync(
			name,
			Agree(marriage.Id, marriage.WitnessIds) with
			{
				Custody = [new(childId, CustodyHolder.Both), new(childId, CustodyHolder.Wife)],
			}
		);

		result
			.ErrorOrNull()
			.Should()
			.BeOfType<CreateDivorceCertificate.Error.InvalidItems>()
			.Which.ItemErrors.Keys.Should()
			.BeEquivalentTo($"custody.{childId.Value}");
	}

	[Fact]
	public async Task Handle_WithAWitnessWhoIsOneOfTheCouple_ReportsTheWitness()
	{
		var name = TestDb.NewName();
		var marriage = await TestDb.SeedMarriageAsync(name);

		var result = await HandleAsync(
			name,
			Agree(marriage.Id, marriage.WitnessIds[0], marriage.HusbandId)
		);

		result
			.ErrorOrNull()
			.Should()
			.BeOfType<CreateDivorceCertificate.Error.Divorce>()
			.Which.ItemErrors.Keys.Should()
			.BeEquivalentTo("witnessIds[1]");
	}
}
