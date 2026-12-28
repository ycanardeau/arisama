using System.Collections.Immutable;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using WebApp.AspNetCore.Shared;
using WebApp.CivilRegistration.Domain.MarriageCertificates.Errors;
using WebApp.CivilRegistration.Domain.MarriageCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.People.Entities;
using WebApp.CivilRegistration.Domain.People.ValueObjects;
using WebApp.CivilRegistration.Domain.Registrations;
using WebApp.CivilRegistration.Infrastructure.Persistence;

namespace WebApp.CivilRegistration.MarriageCertificates;

internal sealed class CreateMarriageCertificate(CivilRegistrationRegistry registry) : IEndpoint
{
	/// <param name="SurnameOf">Whose surname the couple takes.</param>
	public sealed record Request(
		PersonId HusbandId,
		PersonId WifeId,
		Spouse? SurnameOf,
		PersonId?[]? WitnessIds
	);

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

		public sealed record Marriage(MarriageError Reason) : Error, IHasItemErrors
		{
			public IReadOnlyDictionary<string, string[]> ItemErrors =>
				Reason switch
				{
					MarriageError.NotEnoughWitnesses x =>
						CivilRegistration.ItemErrors.NotEnoughWitnesses(x.Required),
					MarriageError.IneligibleWitnesses x =>
						CivilRegistration.ItemErrors.IneligibleWitnesses(x.Witnesses),
					_ => CivilRegistration.ItemErrors.None,
				};
		}

		[Status(409)]
		public sealed record ChangedMeanwhile : Error;
	}

	private static Result<CivilRegistrationCommand.RegisterMarriage, Error> ToCommand(
		Request request
	)
	{
		var items = new RequestItems();
		var surnameOf = items.Choice("surnameOf", request.SurnameOf);
		var witnessIds = items.RequiredEach("witnessIds", request.WitnessIds);

		return items.ToResult(
			() =>
				new CivilRegistrationCommand.RegisterMarriage(
					MarriageCertificateId.CreateVersion7(),
					request.HusbandId,
					request.WifeId,
					surnameOf!.Value,
					witnessIds
				),
			Error (x) => new Error.InvalidItems(x)
		);
	}

	private async Task<Result<ImmutableDictionary<PersonId, Person>, Error>> GetPeopleAsync(
		CivilRegistrationCommand.RegisterMarriage command,
		CancellationToken cancellationToken
	)
	{
		var people = await registry.FindPeopleAsync(
			[command.HusbandId, command.WifeId, .. command.WitnessIds],
			cancellationToken
		);

		return people is null ? new Error.NotFound() : people;
	}

	public Task<Result<Response, Error>> Handle(
		Request request,
		CancellationToken cancellationToken
	)
	{
		return ToCommand(request)
			.FlatMap(command =>
				GetPeopleAsync(command, cancellationToken)
					.FlatMap(people =>
						CivilRegistrationDecider
							.Decide(command, people)
							.MapError(Error (e) => new Error.Marriage(e))
							.FlatMap(events =>
								registry
									.SaveAsync(events, people, cancellationToken)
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
