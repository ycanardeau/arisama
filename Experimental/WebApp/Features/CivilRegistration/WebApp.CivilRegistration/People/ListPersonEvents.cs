using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using WebApp.AspNetCore.Shared;
using WebApp.CivilRegistration.Domain.People.ValueObjects;
using WebApp.CivilRegistration.Domain.Registrations;
using WebApp.CivilRegistration.Infrastructure.Persistence;

namespace WebApp.CivilRegistration.People;

/// <summary>
/// What is behind a person's history, to look at: the events in the JSON they are stored in, and
/// not in one of the API's own.
/// </summary>
internal sealed class ListPersonEvents(ApplicationDbContext dbContext) : IEndpoint
{
	/// <param name="Events">Oldest first, one for each status in the person's history.</param>
	public sealed record Response(JsonElement[] Events);

	// Everybody has at least the event of being registered.
	private async Task<Result<CivilRegistrationEvent[], NotFound>> GetEventsAsync(
		PersonId id,
		CancellationToken cancellationToken
	)
	{
		var rows = await dbContext
			.Events.AsNoTracking()
			.Where(x => x.PersonIds.Contains(id.Value))
			.OrderBy(x => x.Sequence)
			.ToListAsync(cancellationToken);

		return rows.Count == 0 ? new NotFound() : rows.Select(x => x.Event).ToArray();
	}

	public Task<Result<Response, NotFound>> Handle(PersonId id, CancellationToken cancellationToken)
	{
		return GetEventsAsync(id, cancellationToken)
			.Map(events => new Response(
				Events: [.. events.Select(PersistenceJson.SerializeToElement)]
			));
	}

	public static void Map(IEndpointRouteBuilder endpoints)
	{
		endpoints
			.MapGet(
				"/civil-registration/people/{id}/events",
				(PersonId id, ListPersonEvents handler, CancellationToken cancellationToken) =>
					handler.Handle(id, cancellationToken).ToApiResult()
			)
			.WithTags("Civil Registration - People");
	}
}
