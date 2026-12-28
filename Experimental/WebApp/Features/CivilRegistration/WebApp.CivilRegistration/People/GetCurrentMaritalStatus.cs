using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using WebApp.AspNetCore.Shared;
using WebApp.CivilRegistration.Domain.People.ValueObjects;
using WebApp.CivilRegistration.Domain.Registrations;
using WebApp.CivilRegistration.Infrastructure.Persistence;

namespace WebApp.CivilRegistration.People;

internal sealed class GetCurrentMaritalStatus(ApplicationDbContext dbContext) : IEndpoint
{
	public sealed record Response(MaritalStatusDto MaritalStatus);

	// Everybody has at least the event of being registered.
	private async Task<Result<CivilRegistrationEvent, NotFound>> GetLatestEventAsync(
		PersonId id,
		CancellationToken cancellationToken
	)
	{
		var row = await dbContext
			.Events.AsNoTracking()
			.Where(x => x.PersonIds.Contains(id.Value))
			.OrderByDescending(x => x.Sequence)
			.FirstOrDefaultAsync(cancellationToken);

		return row is null ? new NotFound() : row.Event;
	}

	public Task<Result<Response, NotFound>> Handle(PersonId id, CancellationToken cancellationToken)
	{
		return GetLatestEventAsync(id, cancellationToken)
			.Map(x => new Response(MaritalStatus: MaritalStatusDto.From(x, id)));
	}

	public static void Map(IEndpointRouteBuilder endpoints)
	{
		endpoints
			.MapGet(
				"/civil-registration/people/{id}/marital-status",
				(
					PersonId id,
					GetCurrentMaritalStatus handler,
					CancellationToken cancellationToken
				) => handler.Handle(id, cancellationToken).ToApiResult()
			)
			.WithTags("Civil Registration - People");
	}
}
