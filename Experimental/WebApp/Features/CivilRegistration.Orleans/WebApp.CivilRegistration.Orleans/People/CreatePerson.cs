using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using WebApp.AspNetCore.Shared;
using WebApp.CivilRegistration.Orleans.Infrastructure.Grains.Abstractions;

namespace WebApp.CivilRegistration.Orleans.People;

internal sealed class CreatePerson(IGrainFactory grains) : IEndpoint
{
	public sealed record Request(int Age, ApiGender Gender);

	public sealed record Response(Guid Id);

	public Task<Result<Response, CivilRegistrationOrleansError>> Handle(
		Request request,
		CancellationToken cancellationToken
	)
	{
		var personGrain = grains.GetGrain<IPersonGrain>(Guid.CreateVersion7());

		return personGrain.Initialize().Map(_ => new Response(Id: personGrain.GetPrimaryKey()));
	}

	public static void Map(IEndpointRouteBuilder endpoints)
	{
		endpoints
			.MapPost(
				"/orleans/civil-registration/people",
				(Request request, CreatePerson handler, CancellationToken cancellationToken) =>
					handler.Handle(request, cancellationToken).ToApiResult()
			)
			.WithTags("Orleans - Civil Registration - People");
	}
}
