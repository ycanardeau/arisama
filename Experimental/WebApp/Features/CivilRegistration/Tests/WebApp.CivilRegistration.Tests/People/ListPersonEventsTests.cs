using System.Text.Json;
using WebApp.CivilRegistration.People;

namespace WebApp.CivilRegistration.Tests.People;

public class ListPersonEventsTests
{
	[Fact]
	public async Task Handle_WhenPersonDoesNotExist_ReturnsNotFound()
	{
		await using var context = TestDb.Create(TestDb.NewName());

		var result = await new ListPersonEvents(context).Handle(
			PersonId.CreateVersion7(),
			CancellationToken.None
		);

		result.ErrorOrNull().Should().BeOfType<NotFound>();
	}

	[Fact]
	public async Task Handle_ReturnsThePersonsOwnEventsAsStored()
	{
		var name = TestDb.NewName();
		var marriage = await TestDb.SeedMarriageAsync(name);
		await using var context = TestDb.Create(name);

		var result = await new ListPersonEvents(context).Handle(
			marriage.WifeId,
			CancellationToken.None
		);

		var expected = $$"""
			[
				{
					"$type": "PersonRegistered",
					"PersonId": "{{marriage.WifeId.Value}}",
					"Name": "Somebody",
					"Age": 28,
					"Gender": "Female",
					"ParentsMarriageCertificateId": null
				},
				{
					"$type": "Married",
					"CertificateId": "{{marriage.Id.Value}}",
					"HusbandId": "{{marriage.HusbandId.Value}}",
					"HusbandAge": 30,
					"WifeId": "{{marriage.WifeId.Value}}",
					"WifeAge": 28,
					"SurnameOf": "Husband",
					"Witnesses": [
						{
							"PersonId": "{{marriage.WitnessIds[0]!.Value.Value}}",
							"Name": "Somebody",
							"Age": 60
						},
						{
							"PersonId": "{{marriage.WitnessIds[1]!.Value.Value}}",
							"Name": "Somebody",
							"Age": 58
						}
					]
				}
			]
			""";
		using var json = JsonDocument.Parse(expected);
		JsonSerializer
			.Serialize(result.ValueOrThrow().Events)
			.Should()
			.Be(JsonSerializer.Serialize(json));
	}
}
