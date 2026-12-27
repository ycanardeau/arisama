using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using WebApp.AspNetCore.Shared;
using WebApp.CivilRegistration.Orleans.Infrastructure.Grains.Abstractions;

namespace WebApp.CivilRegistration.Orleans.MarriageCertificates;

internal sealed class CreateMarriageCertificate(IGrainFactory grains) : IEndpoint
{
	public sealed record Request(Guid HusbandId, Guid WifeId);

	public sealed record Response(Guid Id);

	public Task<Result<Response, CivilRegistrationOrleansError>> Handle(
		Request request,
		CancellationToken cancellationToken
	)
	{
		var husbandGrain = grains.GetGrain<IPersonGrain>(request.HusbandId);

		var wifeGrain = grains.GetGrain<IPersonGrain>(request.WifeId);

		var marriageCertificateGrain = grains.GetGrain<IMarriageCertificateGrain>(
			Guid.CreateVersion7()
		);

		return marriageCertificateGrain
			.Marry(husbandGrain, wifeGrain)
			.Map(_ => new Response(Id: marriageCertificateGrain.GetPrimaryKey()));
	}

	public static void Map(IEndpointRouteBuilder endpoints)
	{
		endpoints
			.MapPost(
				"/orleans/civil-registration/marriage-certificates",
				(
					Request request,
					CreateMarriageCertificate handler,
					CancellationToken cancellationToken
				) => handler.Handle(request, cancellationToken).ToApiResult()
			)
			.WithTags("Orleans - CivilRegistration - Marriage Certificates");
	}
}
