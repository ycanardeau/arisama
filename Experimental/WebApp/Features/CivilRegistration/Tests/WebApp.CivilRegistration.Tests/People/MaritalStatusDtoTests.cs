using System.Text.Json;
using WebApp.CivilRegistration.Domain.DeathCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.DivorceCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.MarriageCertificates.ValueObjects;
using WebApp.CivilRegistration.People;

namespace WebApp.CivilRegistration.Tests.People;

public class MaritalStatusDtoTests
{
	private static readonly MarriageInformation s_marriage = new(
		MarriageCertificateId.CreateVersion7(),
		MarriedAtAge: new(30),
		MarriedWithId: PersonId.CreateVersion7()
	);

	private static readonly DivorceInformation s_divorce = new(
		DivorceCertificateId.CreateVersion7(),
		DivorcedAtAge: new(31),
		DivorcedFromId: PersonId.CreateVersion7()
	);

	private static readonly WidowhoodInformation s_widowhood = new(
		WidowedAtAge: new(32),
		WidowedFromId: PersonId.CreateVersion7()
	);

	private static readonly DeathInformation s_death = new(
		DeathCertificateId.CreateVersion7(),
		DeceasedAtAge: new(33)
	);

	private static readonly MarriageInformationDto s_marriageDto = new(
		MarriageCertificateId: s_marriage.MarriageCertificateId.Value,
		MarriedAtAge: 30,
		MarriedWithId: s_marriage.MarriedWithId.Value
	);

	[Fact]
	public void From_Single()
	{
		MaritalStatusDto
			.From(new MaritalStatus.Single())
			.Should()
			.Be(new MaritalStatusDto.Single());
	}

	[Fact]
	public void From_Married()
	{
		MaritalStatusDto
			.From(new MaritalStatus.Married(s_marriage))
			.Should()
			.Be(new MaritalStatusDto.Married(s_marriageDto));
	}

	[Fact]
	public void From_Divorced()
	{
		MaritalStatusDto
			.From(new MaritalStatus.Divorced(s_marriage, s_divorce))
			.Should()
			.Be(
				new MaritalStatusDto.Divorced(
					s_marriageDto,
					new DivorceInformationDto(
						DivorceCertificateId: s_divorce.DivorceCertificateId.Value,
						DivorcedAtAge: 31,
						DivorcedFromId: s_divorce.DivorcedFromId.Value
					)
				)
			);
	}

	[Fact]
	public void From_Widowed()
	{
		MaritalStatusDto
			.From(new MaritalStatus.Widowed(s_marriage, s_widowhood))
			.Should()
			.Be(
				new MaritalStatusDto.Widowed(
					s_marriageDto,
					new WidowhoodInformationDto(
						WidowedAtAge: 32,
						WidowedFromId: s_widowhood.WidowedFromId.Value
					)
				)
			);
	}

	[Fact]
	public void From_Deceased()
	{
		MaritalStatusDto
			.From(new MaritalStatus.Deceased(s_death))
			.Should()
			.Be(
				new MaritalStatusDto.Deceased(
					new DeathInformationDto(
						DeathCertificateId: s_death.DeathCertificateId.Value,
						DeceasedAtAge: 33
					)
				)
			);
	}

	[Fact]
	public void Serialize_WritesTheStateAsTheDiscriminator()
	{
		MaritalStatusDto[] states =
		[
			.. new MaritalStatus[]
			{
				new MaritalStatus.Single(),
				new MaritalStatus.Married(s_marriage),
				new MaritalStatus.Divorced(s_marriage, s_divorce),
				new MaritalStatus.Widowed(s_marriage, s_widowhood),
				new MaritalStatus.Deceased(s_death),
			}.Select(MaritalStatusDto.From),
		];

		using var json = JsonDocument.Parse(JsonSerializer.Serialize(states));

		json.RootElement.EnumerateArray()
			.Select(x => x.GetProperty("$type").GetString())
			.Should()
			.Equal("Single", "Married", "Divorced", "Widowed", "Deceased");
	}
}
