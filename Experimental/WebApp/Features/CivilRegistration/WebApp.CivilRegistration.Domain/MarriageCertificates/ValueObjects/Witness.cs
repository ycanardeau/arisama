using WebApp.CivilRegistration.Domain.People.ValueObjects;

namespace WebApp.CivilRegistration.Domain.MarriageCertificates.ValueObjects;

/// <summary>
/// Signed a marriage, or a divorce by agreement. The name and the age are those at the time.
/// </summary>
internal sealed record Witness(PersonId PersonId, string Name, Age Age);
