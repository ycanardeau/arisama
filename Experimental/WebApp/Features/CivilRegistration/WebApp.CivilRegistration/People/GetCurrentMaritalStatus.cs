using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using WebApp.AspNetCore.Shared;
using WebApp.CivilRegistration.Domain.People.Entities;
using WebApp.CivilRegistration.Domain.People.ValueObjects;
using WebApp.CivilRegistration.Infrastructure.Persistence;

namespace WebApp.CivilRegistration.People;

internal sealed class GetCurrentMaritalStatus(ApplicationDbContext dbContext) : IEndpoint
{
	public sealed record Response(MaritalStatusDto MaritalStatus);

	private async Task<Result<Person, NotFound>> GetPersonAsync(
		PersonId id,
		CancellationToken cancellationToken
	)
	{
		var person = await dbContext
			.People.AsNoTracking()
			.Include(x => x.MaritalStateMachine)
			.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

		return person is null ? new NotFound() : person;
	}

	public Task<Result<Response, NotFound>> Handle(PersonId id, CancellationToken cancellationToken)
	{
		return GetPersonAsync(id, cancellationToken)
			.Map(x => new Response(
				MaritalStatus: MaritalStatusDto.From(x.MaritalStateMachine.CurrentState)
			));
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
