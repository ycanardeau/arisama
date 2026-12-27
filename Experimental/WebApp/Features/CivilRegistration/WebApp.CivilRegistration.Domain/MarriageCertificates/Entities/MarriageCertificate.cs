using WebApp.CivilRegistration.Domain.Common.Entities;
using WebApp.CivilRegistration.Domain.MarriageCertificates.Errors;
using WebApp.CivilRegistration.Domain.MarriageCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.People.Entities;
using WebApp.CivilRegistration.Domain.People.ValueObjects;

namespace WebApp.CivilRegistration.Domain.MarriageCertificates.Entities;

internal class MarriageCertificate : Entity<MarriageCertificateId>
{
	public PersonId HusbandId { get; set; }
	public required Person Husband { get; set; }
	public PersonId WifeId { get; set; }
	public required Person Wife { get; set; }

	private MarriageCertificate() { }

	private Result<MarriageCertificate, MarriageError> Marry()
	{
		return Husband == Wife ? new MarriageError.SameIndividual()
			: Husband.Gender == Wife.Gender ? new MarriageError.SameSexMarriage()
			: !Husband.CanBeHusband ? new MarriageError.IneligibleHusband()
			: !Wife.CanBeWife ? new MarriageError.IneligibleWife()
			: Husband
				.Marry(new MarryCommand(this, Wife))
				.FlatMap(x => Wife.Marry(new MarryCommand(this, Husband)))
				.Map(x => this);
	}

	public static Result<MarriageCertificate, MarriageError> Create(CreateCommand command)
	{
		var marriageCertificate = new MarriageCertificate
		{
			Id = MarriageCertificateId.CreateVersion7(),
			Husband = command.Husband,
			Wife = command.Wife,
		};

		return marriageCertificate.Marry();
	}
}
