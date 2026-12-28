using WebApp.CivilRegistration.Domain.People.ValueObjects;

namespace WebApp.CivilRegistration.Domain.DivorceCertificates.ValueObjects;

internal enum CustodyHolder
{
	Husband = 1,
	Wife = 2,
	Both = 3,
}

/// <summary>Who has custody of a minor child after a divorce.</summary>
internal sealed record Custody(PersonId ChildId, CustodyHolder Holder);
