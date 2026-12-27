using System.Text.Json.Serialization;

namespace WebApp.CivilRegistration.Orleans.People;

internal sealed record MarriageInformationDto(
	int MarriageCertificateId,
	int MarriedAtAge,
	int MarriedWithId
);

internal sealed record DivorceInformationDto(
	int DivorceCertificateId,
	int DivorcedAtAge,
	int DivorcedFromId
);

internal sealed record WidowhoodInformationDto(int WidowedAtAge, int WidowedFromId);

internal sealed record DeathInformationDto(int DeathCertificateId, int DeceasedAtAge);

[JsonDerivedType(typeof(SingleStateDto), typeDiscriminator: "Single")]
[JsonDerivedType(typeof(MarriedStateDto), typeDiscriminator: "Married")]
[JsonDerivedType(typeof(DivorcedStateDto), typeDiscriminator: "Divorced")]
[JsonDerivedType(typeof(WidowedStateDto), typeDiscriminator: "Widowed")]
[JsonDerivedType(typeof(DeceasedStateDto), typeDiscriminator: "Deceased")]
internal closed record MaritalStatusDto
{
	public required int Version { get; init; }
}

internal sealed record SingleStateDto : MaritalStatusDto;

internal sealed record MarriedStateDto : MaritalStatusDto
{
	public required MarriageInformationDto MarriageInformation { get; init; }
}

internal sealed record DivorcedStateDto : MaritalStatusDto
{
	public required MarriageInformationDto MarriageInformation { get; init; }
	public required DivorceInformationDto DivorceInformation { get; init; }
}

internal sealed record WidowedStateDto : MaritalStatusDto
{
	public required MarriageInformationDto MarriageInformation { get; init; }
	public required WidowhoodInformationDto WidowhoodInformation { get; init; }
}

internal sealed record DeceasedStateDto : MaritalStatusDto
{
	public required DeathInformationDto DeathInformation { get; init; }
}
