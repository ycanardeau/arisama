using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using WebApp.AspNetCore.Shared;
using WebApp.CivilRegistration.Infrastructure.Persistence;

namespace WebApp.CivilRegistration.People;

internal sealed class ListPeople(ApplicationDbContext dbContext) : IEndpoint
{
	public sealed record Response(PersonDto[] People);

	public async Task<Response> Handle(CancellationToken cancellationToken)
	{
		var people = await dbContext
			.People.AsNoTracking()
			.Include(x => x.MaritalStateMachine)
			.ToListAsync(cancellationToken);

		return new Response(People: [.. people.Select(PersonDto.From)]);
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
