using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using WebApp.AspNetCore.Shared;
using WebApp.CivilRegistration.Domain.People.ValueObjects;
using WebApp.CivilRegistration.Infrastructure.Persistence;
using WebApp.CivilRegistration.Infrastructure.Persistence.Rows;

namespace WebApp.CivilRegistration.People;

internal sealed class GetPerson(ApplicationDbContext dbContext) : IEndpoint
{
	public sealed record Response(PersonDto Person);

	private async Task<Result<PersonRow, NotFound>> GetPersonAsync(
		PersonId id,
		CancellationToken cancellationToken
	)
	{
		var person = await dbContext
			.People.AsNoTracking()
			.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

		return person is null ? new NotFound() : person;
	}

	private Task<List<EventRow>> GetEventsAsync(PersonId id, CancellationToken cancellationToken)
	{
		return dbContext
			.Events.AsNoTracking()
			.Where(x => x.PersonIds.Contains(id.Value))
			.OrderBy(x => x.Sequence)
			.ToListAsync(cancellationToken);
	}

	public Task<Result<Response, NotFound>> Handle(PersonId id, CancellationToken cancellationToken)
	{
		return GetPersonAsync(id, cancellationToken)
			.Map(async x => new Response(
				Person: PersonDto.From(
					x.ToPerson(),
					(await GetEventsAsync(id, cancellationToken)).Select(y => y.Event)
				)
			));
	}

	public static void Map(IEndpointRouteBuilder endpoints)
	{
		endpoints
			.MapGet(
				"/civil-registration/people/{id}",
				(PersonId id, GetPerson handler, CancellationToken cancellationToken) =>
					handler.Handle(id, cancellationToken).ToApiResult()
			)
			.WithTags("Civil Registration - People");
	}
}
