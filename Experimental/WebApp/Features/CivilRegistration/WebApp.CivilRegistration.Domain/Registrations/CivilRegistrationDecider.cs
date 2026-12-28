using System.Collections.Immutable;
using WebApp.CivilRegistration.Domain.DeathCertificates.Errors;
using WebApp.CivilRegistration.Domain.DivorceCertificates.Errors;
using WebApp.CivilRegistration.Domain.DivorceCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.MarriageCertificates.Errors;
using WebApp.CivilRegistration.Domain.MarriageCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.People.Entities;
using WebApp.CivilRegistration.Domain.People.Errors;
using WebApp.CivilRegistration.Domain.People.Transitions;
using WebApp.CivilRegistration.Domain.People.ValueObjects;
using Command = WebApp.CivilRegistration.Domain.Registrations.CivilRegistrationCommand;
using Event = WebApp.CivilRegistration.Domain.Registrations.CivilRegistrationEvent;
using PeopleById = System.Collections.Immutable.ImmutableDictionary<
	WebApp.CivilRegistration.Domain.People.ValueObjects.PersonId,
	WebApp.CivilRegistration.Domain.People.Entities.Person
>;

namespace WebApp.CivilRegistration.Domain.Registrations;

/// <summary>
/// The rules of the registry as pure functions, after Jérémie Chassaing's Decider: what a
/// command leads to, and what an event changes. The state is everybody the command concerns,
/// not one person, since a certificate changes everybody it names at once.
/// </summary>
/// <remarks>
/// https://thinkbeforecoding.com/post/2021/12/17/functional-event-sourcing-decider. Unlike
/// there, a refusal is an error and not an event, each command has its own errors, and there is
/// no isTerminal: Deceased allows nothing.
/// </remarks>
internal static class CivilRegistrationDecider
{
	private const int RequiredWitnesses = 2;

	public static readonly PeopleById InitialState = PeopleById.Empty;

	private static bool IsMarriedUnder(Person person, MarriageCertificateId marriageCertificateId)
	{
		return person.MaritalStatus is ICanDivorce status
			&& status.MarriageCertificateId == marriageCertificateId;
	}

	/// <param name="people">Both parents of a child, and nobody for anyone else.</param>
	public static Result<ImmutableArray<Event>, InvalidMaritalState> Decide(
		Command.RegisterPerson command,
		PeopleById people
	)
	{
		// A child joins a marriage that has not ended: a divorce decides the custody of every
		// minor child, so none can be added afterwards.
		return
			command.ParentsMarriageCertificateId is { } marriageCertificateId
			&& !people.Values.All(x => IsMarriedUnder(x, marriageCertificateId))
			? new InvalidMaritalState()
			: ImmutableArray.Create<Event>(
				new Event.PersonRegistered(
					command.PersonId,
					command.Name,
					command.Age,
					command.Gender,
					command.ParentsMarriageCertificateId
				)
			);
	}

	private static ImmutableArray<IneligibleWitness> FindIneligibleWitnesses(
		ImmutableArray<PersonId> witnessIds,
		ImmutableArray<PersonId> coupleIds,
		PeopleById people
	)
	{
		WitnessProblem? Check(PersonId id, int index)
		{
			return coupleIds.Contains(id) ? WitnessProblem.OneOfTheCouple
				: witnessIds.IndexOf(id) < index ? WitnessProblem.AlreadyAWitness
				: people[id].MaritalStatus is MaritalStatus.Deceased ? WitnessProblem.Deceased
				: people[id].Age < Person.AdultAge ? WitnessProblem.Minor
				: null;
		}

		return
		[
			.. witnessIds.SelectMany(
				(id, i) =>
					Check(id, i) is { } problem
						? [new IneligibleWitness(i, problem)]
						: Array.Empty<IneligibleWitness>()
			),
		];
	}

	private static Result<ImmutableArray<Witness>, WitnessError> DecideWitnesses(
		ImmutableArray<PersonId> witnessIds,
		ImmutableArray<PersonId> coupleIds,
		PeopleById people
	)
	{
		var ineligible = FindIneligibleWitnesses(witnessIds, coupleIds, people);

		return !ineligible.IsEmpty ? new WitnessError.Ineligible(ineligible)
			: witnessIds.Length < RequiredWitnesses ? new WitnessError.NotEnough(RequiredWitnesses)
			: witnessIds
				.Select(id => new Witness(id, people[id].Name, people[id].Age))
				.ToImmutableArray();
	}

	private static MarriageError? CheckCouple(Person husband, Person wife)
	{
		return husband.Id == wife.Id ? new MarriageError.SameIndividual()
			: husband.Gender == wife.Gender ? new MarriageError.SameSexMarriage()
			: !husband.CanBeHusband ? new MarriageError.IneligibleHusband()
			: !wife.CanBeWife ? new MarriageError.IneligibleWife()
			: husband.MaritalStatus is not ICanMarry || wife.MaritalStatus is not ICanMarry
				? new MarriageError.InvalidMaritalState()
			: !husband.CanMarryAtCurrentAge || !wife.CanMarryAtCurrentAge
				? new MarriageError.NotMarriageable()
			: null;
	}

	/// <param name="people">The couple and the witnesses.</param>
	public static Result<ImmutableArray<Event>, MarriageError> Decide(
		Command.RegisterMarriage command,
		PeopleById people
	)
	{
		var husband = people[command.HusbandId];
		var wife = people[command.WifeId];

		return CheckCouple(husband, wife) is { } error
			? error
			: DecideWitnesses(command.WitnessIds, [husband.Id, wife.Id], people)
				.MapError(e =>
					e.Match<MarriageError>(
						NotEnough: x => new MarriageError.NotEnoughWitnesses(x.Required),
						Ineligible: x => new MarriageError.IneligibleWitnesses(x.Witnesses)
					)
				)
				.Map(witnesses =>
					ImmutableArray.Create<Event>(
						new Event.Married(
							command.CertificateId,
							husband.Id,
							husband.Age,
							wife.Id,
							wife.Age,
							command.SurnameOf,
							witnesses
						)
					)
				);
	}

	private static Result<DivorceGround, DivorceError> DecideGround(
		Command.RegisterDivorce command,
		PeopleById people
	)
	{
		return command.Ground.Match<Result<DivorceGround, DivorceError>>(
			Agreement: x =>
				DecideWitnesses(x.WitnessIds, [command.HusbandId, command.WifeId], people)
					.MapError(e =>
						e.Match<DivorceError>(
							NotEnough: y => new DivorceError.NotEnoughWitnesses(y.Required),
							Ineligible: y => new DivorceError.IneligibleWitnesses(y.Witnesses)
						)
					)
					.Map(DivorceGround (witnesses) => new DivorceGround.Agreement(witnesses)),
			Judgment: x =>
				x.FinalizedOn > command.Today
					? new DivorceError.FinalizedInTheFuture()
					: new DivorceGround.Judgment(x.FinalizedOn)
		);
	}

	// Needed for each minor child and for nobody else, so whether a divorce needs it at all
	// depends on the family.
	private static DivorceError? CheckCustody(
		ImmutableArray<Custody> custody,
		MarriageCertificateId marriageCertificateId,
		PeopleById people
	)
	{
		var minorIds = people
			.Values.Where(x => x.IsMinorChildOf(marriageCertificateId))
			.Select(x => x.Id)
			.ToHashSet();
		var decidedIds = custody.Select(x => x.ChildId).ToHashSet();

		return !minorIds.IsSubsetOf(decidedIds)
				? new DivorceError.CustodyRequired([.. minorIds.Except(decidedIds)])
			: !decidedIds.IsSubsetOf(minorIds)
				? new DivorceError.NotMinorChildren([.. decidedIds.Except(minorIds)])
			: null;
	}

	/// <param name="people">
	/// The couple, all of their children and, for an agreement, the witnesses.
	/// </param>
	public static Result<ImmutableArray<Event>, DivorceError> Decide(
		Command.RegisterDivorce command,
		PeopleById people
	)
	{
		var husband = people[command.HusbandId];
		var wife = people[command.WifeId];

		// The certificate can be of an earlier marriage that has already ended.
		if (
			!IsMarriedUnder(husband, command.MarriageCertificateId)
			|| !IsMarriedUnder(wife, command.MarriageCertificateId)
		)
		{
			return new DivorceError.InvalidMaritalState();
		}

		return DecideGround(command, people)
			.FlatMap(
				Result<ImmutableArray<Event>, DivorceError> (ground) =>
					CheckCustody(command.Custody, command.MarriageCertificateId, people)
						is { } error
						? error
						: ImmutableArray.Create<Event>(
							new Event.Divorced(
								command.CertificateId,
								command.MarriageCertificateId,
								husband.Id,
								husband.Age,
								wife.Id,
								wife.Age,
								ground,
								command.Custody
							)
						)
			);
	}

	/// <param name="people">The deceased and, if they were married, their spouse.</param>
	public static Result<ImmutableArray<Event>, DeathError> Decide(
		Command.RegisterDeath command,
		PeopleById people
	)
	{
		var deceased = people[command.DeceasedId];

		if (deceased.MaritalStatus is not ICanDecease)
		{
			return new DeathError.InvalidMaritalState();
		}

		if (command.DiedOn > command.Today)
		{
			return new DeathError.DiedInTheFuture();
		}

		var died = new Event.Died(
			command.CertificateId,
			deceased.Id,
			deceased.Age,
			command.DiedOn,
			command.Place
		);

		return deceased.MaritalStatus is MaritalStatus.Married married
			? ImmutableArray.Create<Event>(
				died,
				new Event.Widowed(
					command.CertificateId,
					married.MarriageCertificateId,
					married.SpouseId,
					people[married.SpouseId].Age,
					deceased.Id
				)
			)
			: ImmutableArray.Create<Event>(died);
	}

	private static PeopleById SetMaritalStatus(
		this PeopleById people,
		PersonId personId,
		MaritalStatus maritalStatus
	)
	{
		return people.SetItem(personId, people[personId] with { MaritalStatus = maritalStatus });
	}

	/// <summary>
	/// Everybody after the event. It has been registered, so there is nothing to check.
	/// </summary>
	public static PeopleById Evolve(PeopleById people, Event @event)
	{
		return @event.Match(
			PersonRegistered: x =>
				people.Add(
					x.PersonId,
					new Person(
						x.PersonId,
						x.Name,
						x.Age,
						x.Gender,
						x.ParentsMarriageCertificateId,
						new MaritalStatus.Single()
					)
				),
			Married: x =>
				people
					.SetMaritalStatus(
						x.HusbandId,
						new MaritalStatus.Married(x.CertificateId, x.WifeId)
					)
					.SetMaritalStatus(
						x.WifeId,
						new MaritalStatus.Married(x.CertificateId, x.HusbandId)
					),
			Divorced: x =>
				people
					.SetMaritalStatus(x.HusbandId, new MaritalStatus.Divorced())
					.SetMaritalStatus(x.WifeId, new MaritalStatus.Divorced()),
			Died: x => people.SetMaritalStatus(x.PersonId, new MaritalStatus.Deceased()),
			Widowed: x => people.SetMaritalStatus(x.PersonId, new MaritalStatus.Widowed())
		);
	}
}
