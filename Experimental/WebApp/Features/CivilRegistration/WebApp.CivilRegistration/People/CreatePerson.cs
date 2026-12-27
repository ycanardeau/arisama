using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using WebApp.AspNetCore.Shared;
using WebApp.CivilRegistration.Domain.People.Entities;
using WebApp.CivilRegistration.Domain.People.ValueObjects;
using WebApp.CivilRegistration.Infrastructure.Persistence;

namespace WebApp.CivilRegistration.People;

internal sealed class CreatePerson(ApplicationDbContext dbContext) : IEndpoint
{
	public sealed record Request(Age Age, ApiGender Gender);

	public sealed record Response(Guid Id);

	public async Task<Response> Handle(Request request, CancellationToken cancellationToken)
	{
		var person = Person.Create(
			age: request.Age,
			gender: request.Gender.Match<Gender>(
				Male: () => new Gender.Male(),
				Female: () => new Gender.Female()
			)
		);

		dbContext.People.Add(person);

		await dbContext.SaveChangesAsync(cancellationToken);

		return new Response(Id: person.Id.Value);
	}

	public static void Map(IEndpointRouteBuilder endpoints)
	{
		endpoints
			.MapPost(
				"/civil-registration/people",
				(Request request, CreatePerson handler, CancellationToken cancellationToken) =>
					handler.Handle(request, cancellationToken)
			)
			.WithTags("Civil Registration - People");
	}
}
