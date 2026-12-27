using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using WebApp.AspNetCore.Shared;
using WebApp.CivilRegistration.Domain.DeathCertificates.Entities;
using WebApp.CivilRegistration.Domain.People.Entities;
using WebApp.CivilRegistration.Domain.People.ValueObjects;
using WebApp.CivilRegistration.Infrastructure.Persistence;

namespace WebApp.CivilRegistration.DeathCertificates;

internal sealed class CreateDeathCertificate(ApplicationDbContext dbContext) : IEndpoint
{
	public sealed record Request(PersonId DeceasedId);

	public sealed record Response(Guid Id);

	[GenerateMatch]
	public closed record Error
	{
		private Error() { }

		[Status(404)]
		public sealed record NotFound : Error;

		public sealed record InvalidMaritalState : Error;
	}

	private async Task<Result<Person, Error>> GetDeceasedAsync(
		PersonId deceasedId,
		CancellationToken cancellationToken
	)
	{
		var deceased = await dbContext
			.People.Include(x => x.MaritalStateMachine)
			.SingleOrDefaultAsync(x => x.Id == deceasedId, cancellationToken);

		return deceased is null ? new Error.NotFound() : deceased;
	}

	private async Task<Person?> GetWidowedAsync(
		Person deceased,
		CancellationToken cancellationToken
	)
	{
		return deceased.MaritalStateMachine.CurrentState is not MaritalStatus.Married state
			? null
			: await dbContext
				.People.Include(x => x.MaritalStateMachine)
				.SingleAsync(
					x => x.Id == state.MarriageInformation.MarriedWithId,
					cancellationToken
				);
	}

	public Task<Result<Response, Error>> Handle(
		Request request,
		CancellationToken cancellationToken
	)
	{
		return GetDeceasedAsync(request.DeceasedId, cancellationToken)
			.Map(async x => new CreateCommand(
				Deceased: x,
				Widowed: await GetWidowedAsync(x, cancellationToken)
			))
			.FlatMap(x =>
				DeathCertificate.Create(x).MapError(Error (_) => new Error.InvalidMaritalState())
			)
			.Tap(x => dbContext.DeathCertificates.Add(x))
			.Tap(x => dbContext.SaveChangesAsync(cancellationToken))
			.Map(x => new Response(Id: x.Id.Value));
	}

	public static void Map(IEndpointRouteBuilder endpoints)
	{
		endpoints
			.MapPost(
				"/civil-registration/death-certificates",
				(
					Request request,
					CreateDeathCertificate handler,
					CancellationToken cancellationToken
				) => handler.Handle(request, cancellationToken).ToApiResult()
			)
			.WithTags("Civil Registration - Death Certificates");
	}
}
