using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using WebApp.AspNetCore.Shared;

namespace WebApp.CivilRegistration.Orleans.People;

internal sealed class GetCurrentMaritalStatus : IEndpoint
{
	public sealed record Response(MaritalStatusDto MaritalStatus);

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
				"/orleans/civil-registration/people/{id}/marital-status",
				(Guid id, GetCurrentMaritalStatus handler, CancellationToken cancellationToken) =>
					handler.Handle(id, cancellationToken).ToApiResult()
			)
			.WithTags("Orleans - Civil Registration - People");
	}
}
