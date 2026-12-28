using WebApp.CivilRegistration.Domain.People.Entities;
using WebApp.CivilRegistration.Domain.People.ValueObjects;
using WebApp.CivilRegistration.Domain.Registrations;

namespace WebApp.CivilRegistration.People;

/// <param name="MaritalStatus">The last of the history.</param>
/// <param name="History">Every status the person has had, oldest first.</param>
internal sealed record PersonDto(
	Guid Id,
	string Name,
	ApiGender Gender,
	int Age,
	Guid? ParentsMarriageCertificateId,
	MaritalStatusDto MaritalStatus,
	MaritalStatusDto[] History
)
{
	/// <param name="value">The person.</param>
	/// <param name="events">The person's own, oldest first.</param>
	public static PersonDto From(Person value, IEnumerable<CivilRegistrationEvent> events)
	{
		var history = events.Select(x => MaritalStatusDto.From(x, value.Id)).ToArray();

		return new PersonDto(
			Id: value.Id.Value,
			Name: value.Name,
			Gender: value.Gender.Match(Male: _ => ApiGender.Male, Female: _ => ApiGender.Female),
			Age: value.Age.Value,
			ParentsMarriageCertificateId: value.ParentsMarriageCertificateId?.Value,
			MaritalStatus: history[^1],
			History: history
		);
	}
}
