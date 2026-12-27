using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using WebApp.AspNetCore.Shared;

namespace WebApp.CivilRegistration.Orleans.People;

internal sealed class ListPeople : IEndpoint
{
	public sealed record Response(PersonDto[] People);

	public Task<Result<Response, CivilRegistrationOrleansError>> Handle(
		CancellationToken cancellationToken
	)
	{
		throw new NotImplementedException();
	}

	public static void Map(IEndpointRouteBuilder endpoints)
	{
		endpoints
			.MapGet(
				"/orleans/civil-registration/people",
				(ListPeople handler, CancellationToken cancellationToken) =>
					handler.Handle(cancellationToken).ToApiResult()
			)
			.WithTags("Orleans - Civil Registration - People");
	}
}
