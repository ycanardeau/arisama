using System.Collections.Immutable;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using WebApp.AspNetCore.Shared;
using WebApp.CivilRegistration.Domain.DivorceCertificates.Errors;
using WebApp.CivilRegistration.Domain.DivorceCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.MarriageCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.People.Entities;
using WebApp.CivilRegistration.Domain.People.ValueObjects;
using WebApp.CivilRegistration.Domain.Registrations;
using WebApp.CivilRegistration.Infrastructure.Persistence;

namespace WebApp.CivilRegistration.DivorceCertificates;

internal sealed class CreateDivorceCertificate(
	CivilRegistrationRegistry registry,
	TimeProvider timeProvider
) : IEndpoint
{
	public sealed record CustodyRequest(PersonId ChildId, CustodyHolder? Holder);

	/// <param name="Ground">Decides which of the next two the certificate needs.</param>
	/// <param name="WitnessIds">For an agreement.</param>
	/// <param name="FinalizedOn">For a judgment.</param>
	/// <param name="Custody">One for each minor child of the marriage.</param>
	public sealed record Request(
		MarriageCertificateId MarriageCertificateId,
		ApiDivorceGround? Ground,
		PersonId?[]? WitnessIds,
		DateOnly? FinalizedOn,
		CustodyRequest[]? Custody
	);

	public sealed record Response(Guid Id);

	// By the child and not by the position, since a missing one has none.
	private static string GetCustodyItem(PersonId childId) => $"custody.{childId.Value}";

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

		public sealed record Divorce(DivorceError Reason) : Error, IHasItemErrors
		{
			public IReadOnlyDictionary<string, string[]> ItemErrors =>
				Reason.Match(
					InvalidMaritalState: _ => CivilRegistration.ItemErrors.None,
					NotEnoughWitnesses: x =>
						CivilRegistration.ItemErrors.NotEnoughWitnesses(x.Required),
					IneligibleWitnesses: x =>
						CivilRegistration.ItemErrors.IneligibleWitnesses(x.Witnesses),
					FinalizedInTheFuture: _ =>
						CivilRegistration.ItemErrors.From(
							new InvalidItem("finalizedOn", "Cannot be after today.")
						),
					CustodyRequired: x =>
						CivilRegistration.ItemErrors.From(
							x.ChildIds.Select(id => new InvalidItem(
								GetCustodyItem(id),
								"Choose who has custody."
							))
						),
					NotMinorChildren: x =>
						CivilRegistration.ItemErrors.From(
							x.PersonIds.Select(id => new InvalidItem(
								GetCustodyItem(id),
								"Not a minor child of the marriage."
							))
						)
				);
		}

		[Status(409)]
		public sealed record ChangedMeanwhile : Error;
	}

	private static RequestedDivorceGround ReadAgreement(RequestItems items, Request request)
	{
		items.Absent("finalizedOn", request.FinalizedOn, "Only a judgment becomes final.");
		return new RequestedDivorceGround.Agreement(
			items.RequiredEach("witnessIds", request.WitnessIds)
		);
	}

	private static RequestedDivorceGround ReadJudgment(RequestItems items, Request request)
	{
		items.Absent("witnessIds", request.WitnessIds, "Only an agreement has witnesses.");
		return new RequestedDivorceGround.Judgment(
			items.Required("finalizedOn", request.FinalizedOn)
		);
	}

	private static ImmutableArray<Custody> ReadCustody(RequestItems items, CustodyRequest[] custody)
	{
		items.Unique(custody, x => GetCustodyItem(x.ChildId));
		return
		[
			.. custody.Select(x => new Custody(
				x.ChildId,
				items.Choice(GetCustodyItem(x.ChildId), x.Holder).GetValueOrDefault()
			)),
		];
	}

	private Result<CivilRegistrationCommand.RegisterDivorce, Error> ToCommand(
		Request request,
		CivilRegistrationEvent.Married marriage
	)
	{
		var items = new RequestItems();
		var ground = items
			.Choice("ground", request.Ground)
			?.Match(
				Agreement: () => ReadAgreement(items, request),
				Judgment: () => ReadJudgment(items, request)
			);
		var custody = ReadCustody(items, request.Custody ?? []);

		return items.ToResult(
			() =>
				new CivilRegistrationCommand.RegisterDivorce(
					DivorceCertificateId.CreateVersion7(),
					marriage.CertificateId,
					marriage.HusbandId,
					marriage.WifeId,
					ground!,
					custody,
					timeProvider.GetToday()
				),
			Error (x) => new Error.InvalidItems(x)
		);
	}

	private async Task<Result<CivilRegistrationEvent.Married, Error>> GetMarriageAsync(
		MarriageCertificateId marriageCertificateId,
		CancellationToken cancellationToken
	)
	{
		var marriage = await registry.FindMarriageAsync(marriageCertificateId, cancellationToken);

		return marriage is null ? new Error.NotFound() : marriage;
	}

	private async Task<Result<ImmutableDictionary<PersonId, Person>, Error>> GetPeopleAsync(
		CivilRegistrationCommand.RegisterDivorce command,
		CancellationToken cancellationToken
	)
	{
		var childIds = await registry.FindChildIdsAsync(
			command.MarriageCertificateId,
			cancellationToken
		);
		var witnessIds = command.Ground.Match<ImmutableArray<PersonId>>(
			Agreement: x => x.WitnessIds,
			Judgment: _ => []
		);
		var people = await registry.FindPeopleAsync(
			[command.HusbandId, command.WifeId, .. childIds, .. witnessIds],
			cancellationToken
		);

		return people is null ? new Error.NotFound() : people;
	}

	public Task<Result<Response, Error>> Handle(
		Request request,
		CancellationToken cancellationToken
	)
	{
		return GetMarriageAsync(request.MarriageCertificateId, cancellationToken)
			.FlatMap(marriage => ToCommand(request, marriage))
			.FlatMap(command =>
				GetPeopleAsync(command, cancellationToken)
					.FlatMap(people =>
						CivilRegistrationDecider
							.Decide(command, people)
							.MapError(Error (e) => new Error.Divorce(e))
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
