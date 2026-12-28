using System.Text.Json.Serialization;
using WebApp.CivilRegistration.Domain.DivorceCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.MarriageCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.People.ValueObjects;
using WebApp.CivilRegistration.Domain.Registrations;

namespace WebApp.CivilRegistration.People;

internal sealed record WitnessDto(Guid PersonId, string Name, int Age)
{
	public static WitnessDto From(Witness value)
	{
		return new WitnessDto(
			PersonId: value.PersonId.Value,
			Name: value.Name,
			Age: value.Age.Value
		);
	}
}

internal sealed record CustodyDto(Guid ChildId, CustodyHolder Holder)
{
	public static CustodyDto From(Custody value)
	{
		return new CustodyDto(ChildId: value.ChildId.Value, Holder: value.Holder);
	}
}

[JsonDerivedType(typeof(Agreement), typeDiscriminator: nameof(Agreement))]
[JsonDerivedType(typeof(Judgment), typeDiscriminator: nameof(Judgment))]
internal closed record DivorceGroundDto
{
	private DivorceGroundDto() { }

	public sealed record Agreement(WitnessDto[] Witnesses) : DivorceGroundDto;

	public sealed record Judgment(DateOnly FinalizedOn) : DivorceGroundDto;

	public static DivorceGroundDto From(DivorceGround value)
	{
		return value.Match<DivorceGroundDto>(
			Agreement: x => new Agreement(Witnesses: [.. x.Witnesses.Select(WitnessDto.From)]),
			Judgment: x => new Judgment(FinalizedOn: x.FinalizedOn)
		);
	}
}

/// <summary>A status with how the person got there: what the certificate said.</summary>
[JsonDerivedType(typeof(Single), typeDiscriminator: nameof(Single))]
[JsonDerivedType(typeof(Married), typeDiscriminator: nameof(Married))]
[JsonDerivedType(typeof(Divorced), typeDiscriminator: nameof(Divorced))]
[JsonDerivedType(typeof(Widowed), typeDiscriminator: nameof(Widowed))]
[JsonDerivedType(typeof(Deceased), typeDiscriminator: nameof(Deceased))]
internal closed record MaritalStatusDto
{
	private MaritalStatusDto() { }

	public sealed record Single : MaritalStatusDto;

	public sealed record Married(
		Guid MarriageCertificateId,
		int AtAge,
		Guid SpouseId,
		Spouse SurnameOf,
		WitnessDto[] Witnesses
	) : MaritalStatusDto;

	public sealed record Divorced(
		Guid DivorceCertificateId,
		Guid MarriageCertificateId,
		int AtAge,
		Guid SpouseId,
		DivorceGroundDto Ground,
		CustodyDto[] Custody
	) : MaritalStatusDto;

	public sealed record Widowed(
		Guid DeathCertificateId,
		Guid MarriageCertificateId,
		int AtAge,
		Guid SpouseId
	) : MaritalStatusDto;

	public sealed record Deceased(Guid DeathCertificateId, int AtAge, DateOnly DiedOn, string Place)
		: MaritalStatusDto;

	/// <summary>The status that an event led to for one of the people it is about.</summary>
	public static MaritalStatusDto From(CivilRegistrationEvent value, PersonId personId)
	{
		return value.Match<MaritalStatusDto>(
			PersonRegistered: _ => new Single(),
			Married: x =>
			{
				var isHusband = x.HusbandId == personId;
				return new Married(
					MarriageCertificateId: x.CertificateId.Value,
					AtAge: (isHusband ? x.HusbandAge : x.WifeAge).Value,
					SpouseId: (isHusband ? x.WifeId : x.HusbandId).Value,
					SurnameOf: x.SurnameOf,
					Witnesses: [.. x.Witnesses.Select(WitnessDto.From)]
				);
			},
			Divorced: x =>
			{
				var isHusband = x.HusbandId == personId;
				return new Divorced(
					DivorceCertificateId: x.CertificateId.Value,
					MarriageCertificateId: x.MarriageCertificateId.Value,
					AtAge: (isHusband ? x.HusbandAge : x.WifeAge).Value,
					SpouseId: (isHusband ? x.WifeId : x.HusbandId).Value,
					Ground: DivorceGroundDto.From(x.Ground),
					Custody: [.. x.Custody.Select(CustodyDto.From)]
				);
			},
			Died: x => new Deceased(
				DeathCertificateId: x.CertificateId.Value,
				AtAge: x.Age.Value,
				DiedOn: x.DiedOn,
				Place: x.Place
			),
			Widowed: x => new Widowed(
				DeathCertificateId: x.DeathCertificateId.Value,
				MarriageCertificateId: x.MarriageCertificateId.Value,
				AtAge: x.Age.Value,
				SpouseId: x.DeceasedSpouseId.Value
			)
		);
	}
}
