using System.Text.Json.Serialization;
using WebApp.CivilRegistration.Domain.People.ValueObjects;

namespace WebApp.CivilRegistration.People;

internal sealed record MarriageInformationDto(
	Guid MarriageCertificateId,
	int MarriedAtAge,
	Guid MarriedWithId
)
{
	public static MarriageInformationDto From(MarriageInformation value)
	{
		return new MarriageInformationDto(
			MarriageCertificateId: value.MarriageCertificateId.Value,
			MarriedAtAge: value.MarriedAtAge.Value,
			MarriedWithId: value.MarriedWithId.Value
		);
	}
}

internal sealed record DivorceInformationDto(
	Guid DivorceCertificateId,
	int DivorcedAtAge,
	Guid DivorcedFromId
)
{
	public static DivorceInformationDto From(DivorceInformation value)
	{
		return new DivorceInformationDto(
			DivorceCertificateId: value.DivorceCertificateId.Value,
			DivorcedAtAge: value.DivorcedAtAge.Value,
			DivorcedFromId: value.DivorcedFromId.Value
		);
	}
}

internal sealed record WidowhoodInformationDto(int WidowedAtAge, Guid WidowedFromId)
{
	public static WidowhoodInformationDto From(WidowhoodInformation value)
	{
		return new WidowhoodInformationDto(
			WidowedAtAge: value.WidowedAtAge.Value,
			WidowedFromId: value.WidowedFromId.Value
		);
	}
}

internal sealed record DeathInformationDto(Guid DeathCertificateId, int DeceasedAtAge)
{
	public static DeathInformationDto From(DeathInformation value)
	{
		return new DeathInformationDto(
			DeathCertificateId: value.DeathCertificateId.Value,
			DeceasedAtAge: value.DeceasedAtAge.Value
		);
	}
}

[JsonDerivedType(typeof(Single), typeDiscriminator: nameof(Single))]
[JsonDerivedType(typeof(Married), typeDiscriminator: nameof(Married))]
[JsonDerivedType(typeof(Divorced), typeDiscriminator: nameof(Divorced))]
[JsonDerivedType(typeof(Widowed), typeDiscriminator: nameof(Widowed))]
[JsonDerivedType(typeof(Deceased), typeDiscriminator: nameof(Deceased))]
internal closed record MaritalStatusDto
{
	private MaritalStatusDto() { }

	public sealed record Single() : MaritalStatusDto;

	public sealed record Married(MarriageInformationDto MarriageInformation) : MaritalStatusDto;

	public sealed record Divorced(
		MarriageInformationDto MarriageInformation,
		DivorceInformationDto DivorceInformation
	) : MaritalStatusDto;

	public sealed record Widowed(
		MarriageInformationDto MarriageInformation,
		WidowhoodInformationDto WidowhoodInformation
	) : MaritalStatusDto;

	public sealed record Deceased(DeathInformationDto DeathInformation) : MaritalStatusDto;

	public static MaritalStatusDto From(MaritalStatus value)
	{
		return value.Match<MaritalStatusDto>(
			Single: _ => new Single(),
			Married: x => new Married(
				MarriageInformation: MarriageInformationDto.From(x.MarriageInformation)
			),
			Divorced: x => new Divorced(
				MarriageInformation: MarriageInformationDto.From(x.MarriageInformation),
				DivorceInformation: DivorceInformationDto.From(x.DivorceInformation)
			),
			Widowed: x => new Widowed(
				MarriageInformation: MarriageInformationDto.From(x.MarriageInformation),
				WidowhoodInformation: WidowhoodInformationDto.From(x.WidowhoodInformation)
			),
			Deceased: x => new Deceased(
				DeathInformation: DeathInformationDto.From(x.DeathInformation)
			)
		);
	}
}
