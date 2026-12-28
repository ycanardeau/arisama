using System.Collections.Immutable;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using WebApp.AspNetCore.Shared;
using WebApp.CivilRegistration.Domain.MarriageCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.People.Entities;
using WebApp.CivilRegistration.Domain.People.ValueObjects;
using WebApp.CivilRegistration.Domain.Registrations;
using WebApp.CivilRegistration.Infrastructure.Persistence;

namespace WebApp.CivilRegistration.People;

internal sealed class CreatePerson(CivilRegistrationRegistry registry) : IEndpoint
{
	/// <param name="ParentsMarriageCertificateId">For a child of a married couple.</param>
	public sealed record Request(
		string? Name,
		Age? Age,
		ApiGender? Gender,
		MarriageCertificateId? ParentsMarriageCertificateId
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

		/// <summary>There is no such marriage certificate.</summary>
		[Status(404)]
		public sealed record NotFound : Error;

		/// <summary>The parents are no longer married under the certificate.</summary>
		public sealed record InvalidMaritalState : Error;

		[Status(409)]
		public sealed record ChangedMeanwhile : Error;
	}

	private static Result<CivilRegistrationCommand.RegisterPerson, Error> ToCommand(Request request)
	{
		var items = new RequestItems();
		var name = items.Text("name", request.Name);
		var age = items.Age("age", request.Age);
		var gender = items.Choice("gender", request.Gender);

		return items.ToResult(
			() =>
				new CivilRegistrationCommand.RegisterPerson(
					PersonId.CreateVersion7(),
					name,
					age,
					gender!.Value.Match<Gender>(
						Male: () => new Gender.Male(),
						Female: () => new Gender.Female()
					),
					request.ParentsMarriageCertificateId
				),
			Error (x) => new Error.InvalidItems(x)
		);
	}

	private async Task<Result<ImmutableDictionary<PersonId, Person>, Error>> GetParentsAsync(
		MarriageCertificateId? marriageCertificateId,
		CancellationToken cancellationToken
	)
	{
		if (marriageCertificateId is null)
		{
			return ImmutableDictionary<PersonId, Person>.Empty;
		}

		var marriage = await registry.FindMarriageAsync(
			marriageCertificateId.Value,
			cancellationToken
		);
		var parents = marriage is null
			? null
			: await registry.FindPeopleAsync(
				[marriage.HusbandId, marriage.WifeId],
				cancellationToken
			);

		return parents is null ? new Error.NotFound() : parents;
	}

	public Task<Result<Response, Error>> Handle(
		Request request,
		CancellationToken cancellationToken
	)
	{
		return ToCommand(request)
			.FlatMap(command =>
				GetParentsAsync(command.ParentsMarriageCertificateId, cancellationToken)
					.FlatMap(parents =>
						CivilRegistrationDecider
							.Decide(command, parents)
							.MapError(Error (_) => new Error.InvalidMaritalState())
							.FlatMap(events =>
								registry
									.SaveAsync(events, parents, cancellationToken)
									.MapError(Error (_) => new Error.ChangedMeanwhile())
							)
					)
					.Map(_ => new Response(Id: command.PersonId.Value))
			);
	}

	public static void Map(IEndpointRouteBuilder endpoints)
	{
		endpoints
			.MapPost(
				"/civil-registration/people",
				(Request request, CreatePerson handler, CancellationToken cancellationToken) =>
					handler.Handle(request, cancellationToken).ToApiResult()
			)
			.WithTags("Civil Registration - People");
	}
}
