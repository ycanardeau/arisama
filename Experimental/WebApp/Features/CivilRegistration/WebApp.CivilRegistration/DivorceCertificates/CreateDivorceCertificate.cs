using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using WebApp.AspNetCore.Shared;
using WebApp.CivilRegistration.Domain.DivorceCertificates.Entities;
using WebApp.CivilRegistration.Domain.MarriageCertificates.ValueObjects;
using WebApp.CivilRegistration.Infrastructure.Persistence;
using MarriageCertificate = WebApp.CivilRegistration.Domain.MarriageCertificates.Entities.MarriageCertificate;

namespace WebApp.CivilRegistration.DivorceCertificates;

internal sealed class CreateDivorceCertificate(ApplicationDbContext dbContext) : IEndpoint
{
	public sealed record Request(MarriageCertificateId MarriageCertificateId);

	public sealed record Response(Guid Id);

	[GenerateMatch]
	public closed record Error
	{
		private Error() { }

		[Status(404)]
		public sealed record NotFound : Error;

		public sealed record InvalidMaritalState : Error;
	}

	private async Task<Result<MarriageCertificate, Error>> GetMarriageCertificateAsync(
		MarriageCertificateId marriageCertificateId,
		CancellationToken cancellationToken
	)
	{
		var marriageCertificate = await dbContext
			.MarriageCertificates.Include(x => x.Husband.MaritalStateMachine)
			.Include(x => x.Wife.MaritalStateMachine)
			.SingleOrDefaultAsync(x => x.Id == marriageCertificateId, cancellationToken);

		return marriageCertificate is null ? new Error.NotFound() : marriageCertificate;
	}

	public Task<Result<Response, Error>> Handle(
		Request request,
		CancellationToken cancellationToken
	)
	{
		return GetMarriageCertificateAsync(request.MarriageCertificateId, cancellationToken)
			.FlatMap(x =>
				DivorceCertificate
					.Create(new CreateCommand(MarriageCertificate: x))
					.MapError(Error (_) => new Error.InvalidMaritalState())
			)
			.Tap(x => dbContext.DivorceCertificates.Add(x))
			.Tap(x => dbContext.SaveChangesAsync(cancellationToken))
			.Map(x => new Response(Id: x.Id.Value));
	}

	public static void Map(IEndpointRouteBuilder endpoints)
	{
		endpoints
			.MapPost(
				"/civil-registration/divorce-certificates",
				(
					Request request,
					CreateDivorceCertificate handler,
					CancellationToken cancellationToken
				) => handler.Handle(request, cancellationToken).ToApiResult()
			)
			.WithTags("Civil Registration - Divorce Certificates");
	}
}
