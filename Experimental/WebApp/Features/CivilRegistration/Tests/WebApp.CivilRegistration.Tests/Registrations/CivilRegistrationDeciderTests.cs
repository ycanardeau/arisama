using System.Collections.Immutable;
using WebApp.CivilRegistration.Domain.DeathCertificates.Errors;
using WebApp.CivilRegistration.Domain.DeathCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.DivorceCertificates.Errors;
using WebApp.CivilRegistration.Domain.DivorceCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.MarriageCertificates.Errors;
using WebApp.CivilRegistration.Domain.MarriageCertificates.ValueObjects;
using WebApp.CivilRegistration.Domain.People.Errors;
using WebApp.CivilRegistration.Domain.Registrations;
using Command = WebApp.CivilRegistration.Domain.Registrations.CivilRegistrationCommand;
using Event = WebApp.CivilRegistration.Domain.Registrations.CivilRegistrationEvent;

namespace WebApp.CivilRegistration.Tests.Registrations;

/// <summary>
/// The rules on their own: given what was registered before, when a command comes, then these
/// events or this error.
/// </summary>
public class CivilRegistrationDeciderTests
{
	private static readonly DateOnly s_today = TestTime.Today;

	private static readonly PersonId s_husbandId = PersonId.CreateVersion7();

	private static readonly PersonId s_wifeId = PersonId.CreateVersion7();

	private static readonly PersonId s_otherManId = PersonId.CreateVersion7();

	private static readonly PersonId s_otherWomanId = PersonId.CreateVersion7();

	private static readonly PersonId s_childId = PersonId.CreateVersion7();

	private static readonly MarriageCertificateId s_marriageId =
		MarriageCertificateId.CreateVersion7();

	private static readonly RequestedDivorceGround s_agreement =
		new RequestedDivorceGround.Agreement(TestPeople.WitnessIds);

	private static Event.PersonRegistered Registered(PersonId id, Gender gender, int age)
	{
		return new(id, "Somebody", new(age), gender, null);
	}

	private static Event.PersonRegistered RegisteredChild(int age)
	{
		return new(s_childId, "Child", new(age), new Gender.Male(), s_marriageId);
	}

	private static Event.Married Married(
		MarriageCertificateId id,
		PersonId husbandId,
		PersonId wifeId
	)
	{
		return new(id, husbandId, new(30), wifeId, new(28), Spouse.Husband, TestPeople.Witnesses);
	}

	private static readonly ImmutableArray<Event> s_witnesses =
	[
		.. TestPeople.Witnesses.Select(x => new Event.PersonRegistered(
			x.PersonId,
			x.Name,
			x.Age,
			new Gender.Male(),
			null
		)),
	];

	private static readonly ImmutableArray<Event> s_people =
	[
		.. s_witnesses,
		Registered(s_husbandId, new Gender.Male(), 30),
		Registered(s_wifeId, new Gender.Female(), 28),
		Registered(s_otherManId, new Gender.Male(), 35),
		Registered(s_otherWomanId, new Gender.Female(), 25),
	];

	private static readonly ImmutableArray<Event> s_married =
	[
		.. s_people,
		Married(s_marriageId, s_husbandId, s_wifeId),
	];

	private static ImmutableDictionary<PersonId, Person> Replay(IEnumerable<Event> events)
	{
		return events.Aggregate(
			CivilRegistrationDecider.InitialState,
			CivilRegistrationDecider.Evolve
		);
	}

	private static Command.RegisterMarriage Marry(
		PersonId? husbandId = null,
		PersonId? wifeId = null,
		ImmutableArray<PersonId>? witnessIds = null
	)
	{
		return new(
			MarriageCertificateId.CreateVersion7(),
			husbandId ?? s_husbandId,
			wifeId ?? s_wifeId,
			Spouse.Wife,
			witnessIds ?? TestPeople.WitnessIds
		);
	}

	private static Command.RegisterDivorce Divorce(
		RequestedDivorceGround ground,
		params ImmutableArray<Custody> custody
	)
	{
		return new(
			DivorceCertificateId.CreateVersion7(),
			s_marriageId,
			s_husbandId,
			s_wifeId,
			ground,
			custody,
			s_today
		);
	}

	private static Command.RegisterDeath Die(PersonId id)
	{
		return new(DeathCertificateId.CreateVersion7(), id, s_today, "Tokyo", s_today);
	}

	private static ImmutableArray<Event> After(
		ImmutableArray<Event> given,
		Command.RegisterDivorce when
	)
	{
		return [.. given, .. CivilRegistrationDecider.Decide(when, Replay(given)).ValueOrThrow()];
	}

	private static ImmutableArray<Event> After(
		ImmutableArray<Event> given,
		Command.RegisterDeath when
	)
	{
		return [.. given, .. CivilRegistrationDecider.Decide(when, Replay(given)).ValueOrThrow()];
	}

	private static MarriageError? Refuse(IEnumerable<Event> given, Command.RegisterMarriage when)
	{
		return CivilRegistrationDecider.Decide(when, Replay(given)).ErrorOrNull();
	}

	private static DivorceError? Refuse(IEnumerable<Event> given, Command.RegisterDivorce when)
	{
		return CivilRegistrationDecider.Decide(when, Replay(given)).ErrorOrNull();
	}

	// Everybody in every status, for the rules about who can do what.
	private static ImmutableArray<Event> HusbandIn(string status)
	{
		var given = status switch
		{
			nameof(MaritalStatus.Single) => s_people,
			nameof(MaritalStatus.Married) => s_married,
			nameof(MaritalStatus.Divorced) => After(s_married, Divorce(s_agreement)),
			nameof(MaritalStatus.Widowed) => After(s_married, Die(s_wifeId)),
			nameof(MaritalStatus.Deceased) => After(s_people, Die(s_husbandId)),
			_ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
		};

		Replay(given)[s_husbandId].MaritalStatus.GetType().Name.Should().Be(status);

		return given;
	}

	[Fact]
	public void Marriage_RecordsWhatTheCertificateSaid()
	{
		var command = Marry();

		CivilRegistrationDecider
			.Decide(command, Replay(s_people))
			.ValueOrThrow()
			.Should()
			.BeEquivalentTo([
				new Event.Married(
					command.CertificateId,
					s_husbandId,
					new(30),
					s_wifeId,
					new(28),
					Spouse.Wife,
					TestPeople.Witnesses
				),
			]);
	}

	[Fact]
	public void Married_MarriesThemToEachOther()
	{
		var people = Replay(s_married);

		people[s_husbandId]
			.MaritalStatus.Should()
			.Be(new MaritalStatus.Married(s_marriageId, s_wifeId));
		people[s_wifeId]
			.MaritalStatus.Should()
			.Be(new MaritalStatus.Married(s_marriageId, s_husbandId));
	}

	[Fact]
	public void Marriage_OfPeopleWhoCannotMarryEachOther_IsRefused()
	{
		Refuse(s_people, Marry(wifeId: s_husbandId))
			.Should()
			.Be(new MarriageError.SameIndividual());
		Refuse(s_people, Marry(wifeId: s_otherManId))
			.Should()
			.Be(new MarriageError.SameSexMarriage());
		Refuse(s_people, Marry(husbandId: s_wifeId, wifeId: s_husbandId))
			.Should()
			.Be(new MarriageError.IneligibleHusband());
	}

	[Theory]
	[InlineData(18, 16, true)]
	[InlineData(17, 16, false)]
	[InlineData(18, 15, false)]
	public void Marriage_NeedsBothToBeOfMarriageableAge(int husbandAge, int wifeAge, bool expected)
	{
		var error = Refuse(
			[
				.. s_witnesses,
				Registered(s_husbandId, new Gender.Male(), husbandAge),
				Registered(s_wifeId, new Gender.Female(), wifeAge),
			],
			Marry()
		);

		error.Should().Be(expected ? null : new MarriageError.NotMarriageable());
	}

	[Theory]
	[InlineData(nameof(MaritalStatus.Single), true)]
	[InlineData(nameof(MaritalStatus.Married), false)]
	[InlineData(nameof(MaritalStatus.Divorced), true)]
	[InlineData(nameof(MaritalStatus.Widowed), true)]
	[InlineData(nameof(MaritalStatus.Deceased), false)]
	public void Marriage_NeedsAStatusToMarryFrom(string status, bool expected)
	{
		Refuse(HusbandIn(status), Marry(wifeId: s_otherWomanId))
			.Should()
			.Be(expected ? null : new MarriageError.InvalidMaritalState());
	}

	[Fact]
	public void Marriage_WhenTheWifeIsMarried_IsRefused()
	{
		Refuse(s_married, Marry(husbandId: s_otherManId))
			.Should()
			.Be(new MarriageError.InvalidMaritalState());
	}

	private static void AssertWitnessesRefused(
		ImmutableArray<Event> given,
		ImmutableArray<PersonId> witnessIds,
		params IneligibleWitness[] expected
	)
	{
		Refuse(given, Marry(s_otherManId, s_otherWomanId, witnessIds))
			.Should()
			.BeOfType<MarriageError.IneligibleWitnesses>()
			.Which.Witnesses.Should()
			.Equal(expected);
	}

	[Theory]
	[InlineData(0)]
	[InlineData(1)]
	public void MarriageAndAgreement_NeedTwoWitnesses(int count)
	{
		ImmutableArray<PersonId> witnessIds = [.. TestPeople.WitnessIds.Take(count)];

		Refuse(s_people, Marry(witnessIds: witnessIds))
			.Should()
			.Be(new MarriageError.NotEnoughWitnesses(2));
		Refuse(s_married, Divorce(new RequestedDivorceGround.Agreement(witnessIds)))
			.Should()
			.Be(new DivorceError.NotEnoughWitnesses(2));
	}

	[Theory]
	[InlineData(17, false)]
	[InlineData(18, true)]
	public void Witness_HasToBeAnAdult(int age, bool expected)
	{
		var given = s_married.Add(RegisteredChild(age));
		ImmutableArray<PersonId> witnessIds = [TestPeople.WitnessIds[0], s_childId];

		if (expected)
		{
			Refuse(given, Marry(s_otherManId, s_otherWomanId, witnessIds)).Should().BeNull();
		}
		else
		{
			AssertWitnessesRefused(
				given,
				witnessIds,
				new IneligibleWitness(1, WitnessProblem.Minor)
			);
		}
	}

	[Fact]
	public void Witness_HasToBeAliveAndSomeoneElse()
	{
		var id = TestPeople.WitnessIds[0];

		AssertWitnessesRefused(
			After(s_people, Die(s_husbandId)),
			[id, s_husbandId, id, s_otherWomanId],
			new IneligibleWitness(1, WitnessProblem.Deceased),
			new IneligibleWitness(2, WitnessProblem.AlreadyAWitness),
			new IneligibleWitness(3, WitnessProblem.OneOfTheCouple)
		);
	}

	[Fact]
	public void Agreement_WithOneOfTheCoupleAsAWitness_IsRefused()
	{
		Refuse(
				s_married,
				Divorce(new RequestedDivorceGround.Agreement([s_wifeId, TestPeople.WitnessIds[0]]))
			)
			.Should()
			.BeOfType<DivorceError.IneligibleWitnesses>()
			.Which.Witnesses.Should()
			.Equal(new IneligibleWitness(0, WitnessProblem.OneOfTheCouple));
	}

	[Fact]
	public void Agreement_RecordsTheWitnessesAsTheyWere()
	{
		CivilRegistrationDecider
			.Decide(Divorce(s_agreement), Replay(s_married))
			.ValueOrThrow()
			.Should()
			.ContainSingle()
			.Which.Should()
			.BeOfType<Event.Divorced>()
			.Which.Ground.Should()
			.BeOfType<DivorceGround.Agreement>()
			.Which.Witnesses.Should()
			.Equal(TestPeople.Witnesses);
	}

	[Fact]
	public void Judgment_NeedsNoWitnessesButHasToBeFinal()
	{
		Refuse(s_married, Divorce(new RequestedDivorceGround.Judgment(s_today))).Should().BeNull();
		Refuse(s_married, Divorce(new RequestedDivorceGround.Judgment(s_today.AddDays(1))))
			.Should()
			.Be(new DivorceError.FinalizedInTheFuture());
	}

	[Theory]
	[InlineData(nameof(MaritalStatus.Single))]
	[InlineData(nameof(MaritalStatus.Divorced))]
	[InlineData(nameof(MaritalStatus.Widowed))]
	[InlineData(nameof(MaritalStatus.Deceased))]
	public void Divorce_WhenNotMarried_IsRefused(string status)
	{
		Refuse(HusbandIn(status), Divorce(s_agreement))
			.Should()
			.Be(new DivorceError.InvalidMaritalState());
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void Divorce_OfAnEndedMarriage_IsRefusedAfterRemarrying(bool hasWifeRemarried)
	{
		ImmutableArray<Event> given =
		[
			.. After(s_married, Divorce(s_agreement)),
			Married(MarriageCertificateId.CreateVersion7(), s_husbandId, s_otherWomanId),
		];
		if (hasWifeRemarried)
		{
			given = given.Add(
				Married(MarriageCertificateId.CreateVersion7(), s_otherManId, s_wifeId)
			);
		}

		Refuse(given, Divorce(s_agreement)).Should().Be(new DivorceError.InvalidMaritalState());
	}

	[Fact]
	public void Divorce_NeedsTheCustodyOfEveryMinorChild()
	{
		var given = s_married.Add(RegisteredChild(17));

		Refuse(given, Divorce(s_agreement))
			.Should()
			.BeOfType<DivorceError.CustodyRequired>()
			.Which.ChildIds.Should()
			.Equal(s_childId);
		Refuse(given, Divorce(s_agreement, new Custody(s_childId, CustodyHolder.Both)))
			.Should()
			.BeNull();
	}

	[Fact]
	public void Divorce_NeedsNoCustodyOfAnAdultOrDeceasedChild()
	{
		Refuse(s_married.Add(RegisteredChild(18)), Divorce(s_agreement)).Should().BeNull();
		Refuse(After(s_married.Add(RegisteredChild(8)), Die(s_childId)), Divorce(s_agreement))
			.Should()
			.BeNull();
	}

	[Fact]
	public void Divorce_WithCustodyOfAnAdult_IsRefused()
	{
		Refuse(
				s_married.Add(RegisteredChild(18)),
				Divorce(s_agreement, new Custody(s_childId, CustodyHolder.Wife))
			)
			.Should()
			.BeOfType<DivorceError.NotMinorChildren>()
			.Which.PersonIds.Should()
			.Equal(s_childId);
	}

	[Fact]
	public void Child_IsRegisteredOnlyWhileTheParentsAreMarried()
	{
		var command = new Command.RegisterPerson(
			s_childId,
			"Child",
			new(0),
			new Gender.Male(),
			s_marriageId
		);
		PersonId[] parentIds = [s_husbandId, s_wifeId];
		Result<ImmutableArray<Event>, InvalidMaritalState> Decide(IEnumerable<Event> given) =>
			CivilRegistrationDecider.Decide(
				command,
				Replay(given).Where(x => parentIds.Contains(x.Key)).ToImmutableDictionary()
			);

		Decide(s_married).ValueOrThrow().Should().Equal(RegisteredChild(0));
		Decide(After(s_married, Divorce(s_agreement)))
			.ErrorOrNull()
			.Should()
			.Be(new InvalidMaritalState());
	}

	[Fact]
	public void Death_OfAMarriedPerson_WidowsTheSpouse()
	{
		var command = Die(s_wifeId);

		var events = CivilRegistrationDecider.Decide(command, Replay(s_married)).ValueOrThrow();

		events
			.Should()
			.Equal(
				new Event.Died(command.CertificateId, s_wifeId, new(28), s_today, "Tokyo"),
				new Event.Widowed(
					command.CertificateId,
					s_marriageId,
					s_husbandId,
					new(30),
					s_wifeId
				)
			);
		var people = Replay([.. s_married, .. events]);
		people[s_wifeId].MaritalStatus.Should().Be(new MaritalStatus.Deceased());
		people[s_husbandId].MaritalStatus.Should().Be(new MaritalStatus.Widowed());
	}

	[Theory]
	[InlineData(nameof(MaritalStatus.Single), true)]
	[InlineData(nameof(MaritalStatus.Married), true)]
	[InlineData(nameof(MaritalStatus.Divorced), true)]
	[InlineData(nameof(MaritalStatus.Widowed), true)]
	[InlineData(nameof(MaritalStatus.Deceased), false)]
	public void Death_NeedsAPersonWhoIsAlive(string status, bool expected)
	{
		CivilRegistrationDecider
			.Decide(Die(s_husbandId), Replay(HusbandIn(status)))
			.ErrorOrNull()
			.Should()
			.Be(expected ? null : new DeathError.InvalidMaritalState());
	}

	[Fact]
	public void Death_InTheFuture_IsRefused()
	{
		CivilRegistrationDecider
			.Decide(Die(s_husbandId) with { DiedOn = s_today.AddDays(1) }, Replay(s_people))
			.ErrorOrNull()
			.Should()
			.Be(new DeathError.DiedInTheFuture());
	}
}
