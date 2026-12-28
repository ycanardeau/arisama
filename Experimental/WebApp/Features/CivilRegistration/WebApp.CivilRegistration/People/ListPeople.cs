using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using WebApp.AspNetCore.Shared;
using WebApp.CivilRegistration.Infrastructure.Persistence;

namespace WebApp.CivilRegistration.People;

internal sealed class ListPeople(ApplicationDbContext dbContext) : IEndpoint
{
	/// <param name="People">In the order they were registered.</param>
	public sealed record Response(PersonDto[] People);

	public async Task<Response> Handle(CancellationToken cancellationToken)
	{
		// The people first: someone registered in between is then left out, not without events.
		var people = await dbContext
			.People.AsNoTracking()
			.ToDictionaryAsync(x => x.Id.Value, cancellationToken);
		var events = await dbContext
			.Events.AsNoTracking()
			.OrderBy(x => x.Sequence)
			.ToListAsync(cancellationToken);

		return new Response(
			People:
			[
				.. events
					.SelectMany(x => x.PersonIds, (x, personId) => (PersonId: personId, x.Event))
					.GroupBy(x => x.PersonId, x => x.Event)
					.Where(x => people.ContainsKey(x.Key))
					.Select(x => PersonDto.From(people[x.Key].ToPerson(), x)),
			]
		);
	}

	public static void Map(IEndpointRouteBuilder endpoints)
	{
		endpoints
			.MapGet(
				"/civil-registration/people",
				(ListPeople handler, CancellationToken cancellationToken) =>
					handler.Handle(cancellationToken)
			)
			.WithTags("Civil Registration - People");
	}
}
