using System.Collections.Immutable;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using WebApp.AspNetCore.Shared;
using WebApp.CivilRegistration.Domain.DeathCertificates.Errors;
using WebApp.CivilRegistration.Domain.DeathCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.People.Entities;
using WebApp.CivilRegistration.Domain.People.ValueObjects;
using WebApp.CivilRegistration.Domain.Registrations;
using WebApp.CivilRegistration.Infrastructure.Persistence;

namespace WebApp.CivilRegistration.DeathCertificates;

internal sealed class CreateDeathCertificate(
	CivilRegistrationRegistry registry,
	TimeProvider timeProvider
) : IEndpoint
{
	public sealed record Request(PersonId DeceasedId, DateOnly? DiedOn, string? Place);

	public sealed record Response(Guid Id);

	[GenerateMatch]
	public closed record Error
	{
		private Error() { }

		[Status(400)]
		public sealed record InvalidItems(ImmutableArray<InvalidItem> Items) : Error, IHasItemErrors
		{
			public IReadOnlyDictionary<string, string[]> ItemErrors =>
				CivilRegistration.ItemErrors.From(Items);
		}

		[Status(404)]
		public sealed record NotFound : Error;

		public sealed record Death(DeathError Reason) : Error, IHasItemErrors
		{
			public IReadOnlyDictionary<string, string[]> ItemErrors =>
				Reason is DeathError.DiedInTheFuture
					? CivilRegistration.ItemErrors.From(
						new InvalidItem("diedOn", "Cannot be after today.")
					)
					: CivilRegistration.ItemErrors.None;
		}

		[Status(409)]
		public sealed record ChangedMeanwhile : Error;
	}

	private Result<CivilRegistrationCommand.RegisterDeath, Error> ToCommand(Request request)
	{
		var items = new RequestItems();
		var diedOn = items.Required("diedOn", request.DiedOn);
		var place = items.Text("place", request.Place);

		return items.ToResult(
			() =>
				new CivilRegistrationCommand.RegisterDeath(
					DeathCertificateId.CreateVersion7(),
					request.DeceasedId,
					diedOn,
					place,
					timeProvider.GetToday()
				),
			Error (x) => new Error.InvalidItems(x)
		);
	}

	private async Task<Result<ImmutableDictionary<PersonId, Person>, Error>> GetCoupleAsync(
		PersonId deceasedId,
		CancellationToken cancellationToken
	)
	{
		var deceased = await registry.FindPeopleAsync([deceasedId], cancellationToken);
		var couple = deceased?[deceasedId].MaritalStatus is MaritalStatus.Married married
			? await registry.FindPeopleAsync([deceasedId, married.SpouseId], cancellationToken)
			: deceased;

		return couple is null ? new Error.NotFound() : couple;
	}

	public Task<Result<Response, Error>> Handle(
		Request request,
		CancellationToken cancellationToken
	)
	{
		return ToCommand(request)
			.FlatMap(command =>
				GetCoupleAsync(command.DeceasedId, cancellationToken)
					.FlatMap(couple =>
						CivilRegistrationDecider
							.Decide(command, couple)
							.MapError(Error (e) => new Error.Death(e))
							.FlatMap(events =>
								registry
									.SaveAsync(events, couple, cancellationToken)
									.MapError(Error (_) => new Error.ChangedMeanwhile())
							)
					)
					.Map(_ => new Response(Id: command.CertificateId.Value))
			);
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
