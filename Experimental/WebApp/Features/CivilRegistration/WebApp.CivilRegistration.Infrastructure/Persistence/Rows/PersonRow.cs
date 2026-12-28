using WebApp.CivilRegistration.Domain.MarriageCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.People.Entities;
using WebApp.CivilRegistration.Domain.People.ValueObjects;

namespace WebApp.CivilRegistration.Infrastructure.Persistence.Rows;

/// <summary>
/// A person as stored. The version changes with every decision that was based on them.
/// </summary>
internal sealed class PersonRow
{
	public PersonId Id { get; private set; }

	public required string Name { get; set; }

	public Age Age { get; private set; }

	public required Gender Gender { get; set; }

	public MarriageCertificateId? ParentsMarriageCertificateId { get; private set; }

	public required MaritalStatus MaritalStatus { get; set; }

	public int Version { get; private set; }

	private PersonRow() { }

	public Person ToPerson()
	{
		return new Person(Id, Name, Age, Gender, ParentsMarriageCertificateId, MaritalStatus);
	}

	/// <summary>The status is the only thing about a person that events change.</summary>
	public void Update(Person person)
	{
		MaritalStatus = person.MaritalStatus;
		Version++;
	}

	public static PersonRow From(Person person)
	{
		return new PersonRow
		{
			Id = person.Id,
			Name = person.Name,
			Age = person.Age,
			Gender = person.Gender,
			ParentsMarriageCertificateId = person.ParentsMarriageCertificateId,
			MaritalStatus = person.MaritalStatus,
			Version = 1,
		};
	}
}
