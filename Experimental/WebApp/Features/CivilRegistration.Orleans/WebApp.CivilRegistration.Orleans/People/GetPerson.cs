using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using WebApp.AspNetCore.Shared;

namespace WebApp.CivilRegistration.Orleans.People;

internal sealed class GetPerson : IEndpoint
{
	public sealed record Response(PersonDto Person);

	public Task<Result<Response, CivilRegistrationOrleansError>> Handle(
		Guid id,
		CancellationToken cancellationToken
	)
	{
		throw new NotImplementedException();
	}

	public static void Map(IEndpointRouteBuilder endpoints)
	{
		endpoints
			.MapGet(
				"/orleans/civil-registration/people/{id}",
				(Guid id, GetPerson handler, CancellationToken cancellationToken) =>
					handler.Handle(id, cancellationToken).ToApiResult()
			)
			.WithTags("Orleans - Civil Registration - People");
	}
}
