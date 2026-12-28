using System.Text.Json;
using WebApp.CivilRegistration.Domain.DeathCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.DivorceCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.MarriageCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.Registrations;
using WebApp.CivilRegistration.People;

namespace WebApp.CivilRegistration.Tests.People;

public class MaritalStatusDtoTests
{
	private static readonly PersonId s_husbandId = PersonId.CreateVersion7();

	private static readonly PersonId s_wifeId = PersonId.CreateVersion7();

	private static readonly PersonId s_childId = PersonId.CreateVersion7();

	private static readonly CivilRegistrationEvent.PersonRegistered s_registered = new(
		s_husbandId,
		"Taro",
		new(30),
		new Gender.Male(),
		null
	);

	private static readonly CivilRegistrationEvent.Married s_married = new(
		MarriageCertificateId.CreateVersion7(),
		s_husbandId,
		new(30),
		s_wifeId,
		new(28),
		Spouse.Wife,
		TestPeople.Witnesses
	);

	private static readonly CivilRegistrationEvent.Divorced s_divorced = new(
		DivorceCertificateId.CreateVersion7(),
		s_married.CertificateId,
		s_husbandId,
		new(30),
		s_wifeId,
		new(28),
		new DivorceGround.Judgment(TestTime.Today),
		[new(s_childId, CustodyHolder.Both)]
	);

	private static readonly CivilRegistrationEvent.Died s_died = new(
		DeathCertificateId.CreateVersion7(),
		s_wifeId,
		new(28),
		TestTime.Today,
		"Tokyo"
	);

	private static readonly CivilRegistrationEvent.Widowed s_widowed = new(
		s_died.CertificateId,
		s_married.CertificateId,
		s_husbandId,
		new(30),
		s_wifeId
	);

	private static void AssertMapped(
		CivilRegistrationEvent value,
		PersonId personId,
		MaritalStatusDto expected
	)
	{
		MaritalStatusDto
			.From(value, personId)
			.Should()
			.BeEquivalentTo(expected, x => x.RespectingRuntimeTypes());
	}

	[Fact]
	public void From_Married_IsAboutTheOther()
	{
		WitnessDto[] witnesses =
		[
			new(TestPeople.WitnessIds[0].Value, "Ichiro", 60),
			new(TestPeople.WitnessIds[1].Value, "Umeko", 58),
		];

		AssertMapped(
			s_married,
			s_husbandId,
			new MaritalStatusDto.Married(
				s_married.CertificateId.Value,
				AtAge: 30,
				SpouseId: s_wifeId.Value,
				Spouse.Wife,
				witnesses
			)
		);
		AssertMapped(
			s_married,
			s_wifeId,
			new MaritalStatusDto.Married(
				s_married.CertificateId.Value,
				AtAge: 28,
				SpouseId: s_husbandId.Value,
				Spouse.Wife,
				witnesses
			)
		);
	}

	[Fact]
	public void From_Divorced()
	{
		AssertMapped(
			s_divorced,
			s_wifeId,
			new MaritalStatusDto.Divorced(
				s_divorced.CertificateId.Value,
				s_married.CertificateId.Value,
				AtAge: 28,
				SpouseId: s_husbandId.Value,
				new DivorceGroundDto.Judgment(TestTime.Today),
				[new(s_childId.Value, CustodyHolder.Both)]
			)
		);
	}

	[Fact]
	public void From_Widowed()
	{
		AssertMapped(
			s_widowed,
			s_husbandId,
			new MaritalStatusDto.Widowed(
				s_died.CertificateId.Value,
				s_married.CertificateId.Value,
				AtAge: 30,
				SpouseId: s_wifeId.Value
			)
		);
	}

	[Fact]
	public void From_Died()
	{
		AssertMapped(
			s_died,
			s_wifeId,
			new MaritalStatusDto.Deceased(
				s_died.CertificateId.Value,
				AtAge: 28,
				TestTime.Today,
				"Tokyo"
			)
		);
	}

	[Fact]
	public void Serialize_WritesTheStatusAsTheDiscriminator()
	{
		MaritalStatusDto[] statuses =
		[
			.. new CivilRegistrationEvent[]
			{
				s_registered,
				s_married,
				s_divorced,
				s_widowed,
				s_died,
			}.Select(x => MaritalStatusDto.From(x, s_husbandId)),
		];

		using var json = JsonDocument.Parse(JsonSerializer.Serialize(statuses));

		json.RootElement.EnumerateArray()
			.Select(x => x.GetProperty("$type").GetString())
			.Should()
			.Equal("Single", "Married", "Divorced", "Widowed", "Deceased");
	}
}
