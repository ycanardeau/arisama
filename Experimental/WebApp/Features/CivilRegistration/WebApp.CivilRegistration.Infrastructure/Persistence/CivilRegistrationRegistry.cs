using System.Collections.Immutable;
using Microsoft.EntityFrameworkCore;
using WebApp.CivilRegistration.Domain.MarriageCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.People.Entities;
using WebApp.CivilRegistration.Domain.People.ValueObjects;
using WebApp.CivilRegistration.Domain.Registrations;
using WebApp.CivilRegistration.Infrastructure.Persistence.Rows;

namespace WebApp.CivilRegistration.Infrastructure.Persistence;

/// <summary>Someone the decision was based on has changed since they were read.</summary>
internal sealed record ChangedMeanwhile;

/// <summary>
/// What the decider works on, as stored: reads the people a command concerns, and saves the
/// events and the statuses they lead to in one transaction.
/// </summary>
internal sealed class CivilRegistrationRegistry(ApplicationDbContext dbContext)
{
	/// <summary>Everybody with these IDs, or null when one of them does not exist.</summary>
	public async Task<ImmutableDictionary<PersonId, Person>?> FindPeopleAsync(
		IEnumerable<PersonId> ids,
		CancellationToken cancellationToken
	)
	{
		var distinctIds = ids.Distinct().ToList();
		var rows = await dbContext
			.People.Where(x => distinctIds.Contains(x.Id))
			.ToListAsync(cancellationToken);

		return rows.Count == distinctIds.Count
			? rows.ToImmutableDictionary(x => x.Id, x => x.ToPerson())
			: null;
	}

	public async Task<CivilRegistrationEvent.Married?> FindMarriageAsync(
		MarriageCertificateId marriageCertificateId,
		CancellationToken cancellationToken
	)
	{
		var rows = await dbContext
			.Events.AsNoTracking()
			.Where(x => x.CertificateId == marriageCertificateId.Value)
			.ToListAsync(cancellationToken);

		return rows.Select(x => x.Event).OfType<CivilRegistrationEvent.Married>().SingleOrDefault();
	}

	public Task<List<PersonId>> FindChildIdsAsync(
		MarriageCertificateId marriageCertificateId,
		CancellationToken cancellationToken
	)
	{
		return dbContext
			.People.Where(x => x.ParentsMarriageCertificateId == marriageCertificateId)
			.Select(x => x.Id)
			.ToListAsync(cancellationToken);
	}

	/// <param name="events">What was decided.</param>
	/// <param name="people">
	/// Everybody it was based on, from <see cref="FindPeopleAsync"/> on this instance.
	/// </param>
	public async Task<Result<ImmutableArray<CivilRegistrationEvent>, ChangedMeanwhile>> SaveAsync(
		ImmutableArray<CivilRegistrationEvent> events,
		ImmutableDictionary<PersonId, Person> people,
		CancellationToken cancellationToken
	)
	{
		var rows = dbContext.People.Local.ToDictionary(x => x.Id);

		// Changed or not: the decision holds only if none of them has changed since, such as a
		// couple divorcing while a child is added.
		foreach (var person in events.Aggregate(people, CivilRegistrationDecider.Evolve).Values)
		{
			if (rows.TryGetValue(person.Id, out var row))
			{
				row.Update(person);
			}
			else
			{
				dbContext.People.Add(PersonRow.From(person));
			}
		}

		dbContext.Events.AddRange(events.Select(EventRow.From));

		try
		{
			await dbContext.SaveChangesAsync(cancellationToken);
			return events;
		}
		catch (DbUpdateConcurrencyException)
		{
			return new ChangedMeanwhile();
		}
	}
}
