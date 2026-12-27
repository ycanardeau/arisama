using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using WebApp.AspNetCore.Shared;
using WebApp.CivilRegistration.Domain.MarriageCertificates.Entities;
using WebApp.CivilRegistration.Domain.MarriageCertificates.Errors;
using WebApp.CivilRegistration.Domain.People.Entities;
using WebApp.CivilRegistration.Domain.People.ValueObjects;
using WebApp.CivilRegistration.Infrastructure.Persistence;

namespace WebApp.CivilRegistration.MarriageCertificates;

internal sealed class CreateMarriageCertificate(ApplicationDbContext dbContext) : IEndpoint
{
	public sealed record Request(PersonId HusbandId, PersonId WifeId);

	public sealed record Response(Guid Id);

	[GenerateMatch]
	public closed record Error
	{
		private Error() { }

		[Status(404)]
		public sealed record NotFound : Error;

		public sealed record Marriage(MarriageError Reason) : Error;
	}

	private async Task<Result<Person, Error>> GetPersonAsync(
		PersonId personId,
		CancellationToken cancellationToken
	)
	{
		var person = await dbContext
			.People.Include(x => x.MaritalStateMachine)
			.SingleOrDefaultAsync(x => x.Id == personId, cancellationToken);

		return person is null ? new Error.NotFound() : person;
	}

	public Task<Result<Response, Error>> Handle(
		Request request,
		CancellationToken cancellationToken
	)
	{
		return GetPersonAsync(request.HusbandId, cancellationToken)
			.Combine(_ => GetPersonAsync(request.WifeId, cancellationToken))
			.FlatMap(x =>
				MarriageCertificate
					.Create(new CreateCommand(Husband: x.Item1, Wife: x.Item2))
					.MapError(Error (e) => new Error.Marriage(e))
			)
			.Tap(x => dbContext.MarriageCertificates.Add(x))
			.Tap(x => dbContext.SaveChangesAsync(cancellationToken))
			.Map(x => new Response(Id: x.Id.Value));
	}

	public static void Map(IEndpointRouteBuilder endpoints)
	{
		endpoints
			.MapPost(
				"/civil-registration/marriage-certificates",
				(
					Request request,
					CreateMarriageCertificate handler,
					CancellationToken cancellationToken
				) => handler.Handle(request, cancellationToken).ToApiResult()
			)
			.WithTags("Civil Registration - Marriage Certificates");
	}
}
