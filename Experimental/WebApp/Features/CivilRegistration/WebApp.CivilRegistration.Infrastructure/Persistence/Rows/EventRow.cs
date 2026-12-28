using WebApp.CivilRegistration.Domain.Registrations;

namespace WebApp.CivilRegistration.Infrastructure.Persistence.Rows;

/// <summary>
/// An event as stored, with what it is looked up by. The sequence is the order of registration.
/// </summary>
internal sealed class EventRow
{
	public long Sequence { get; private set; }

	/// <summary>Null when a person is registered, which takes no certificate here.</summary>
	public Guid? CertificateId { get; private set; }

	/// <summary>Whose history it is part of.</summary>
	public required Guid[] PersonIds { get; set; }

	public required CivilRegistrationEvent Event { get; set; }

	private EventRow() { }

	private static EventRow Create(
		CivilRegistrationEvent @event,
		Guid? certificateId,
		params Guid[] personIds
	)
	{
		return new EventRow
		{
			CertificateId = certificateId,
			PersonIds = personIds,
			Event = @event,
		};
	}

	public static EventRow From(CivilRegistrationEvent @event)
	{
		return @event.Match(
			PersonRegistered: x => Create(x, null, x.PersonId.Value),
			Married: x => Create(x, x.CertificateId.Value, x.HusbandId.Value, x.WifeId.Value),
			Divorced: x => Create(x, x.CertificateId.Value, x.HusbandId.Value, x.WifeId.Value),
			Died: x => Create(x, x.CertificateId.Value, x.PersonId.Value),
			Widowed: x => Create(x, x.DeathCertificateId.Value, x.PersonId.Value)
		);
	}
}
