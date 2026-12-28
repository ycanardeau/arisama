import {
	type ApiResult,
	type Person,
	type PersonEvents,
	type ProblemDetails,
	listPeople,
	listPersonEvents,
	registerDeath,
	registerDivorce,
	registerMarriage,
	registerPerson,
} from '@/features/civil-registration/api/civilRegistrationApi';
import {
	CertificateFormStore,
	type CertificateKind,
} from '@/features/civil-registration/stores/CertificateFormStore';
import { makeAutoObservable, runInAction } from 'mobx';

const adultAge = 18;

export class PersonDetailsStore {
	// Everyone, to name spouses and to choose whom to marry.
	people: Person[] = [];
	events: ApiResult<PersonEvents> | undefined = undefined;
	// The rows of the history whose event is shown.
	openEvents = new Set<number>();
	form: CertificateFormStore | undefined = undefined;
	problem: ProblemDetails | undefined = undefined;
	busy = false;

	readonly id: string;

	constructor(id: string) {
		this.id = id;
		// No decorators: the Vite dev server serves them untransformed, and browsers do not run them yet.
		makeAutoObservable(this, { id: false }, { autoBind: true });
	}

	get person(): Person | undefined {
		return this.people.find((person) => person.id === this.id);
	}

	get others(): Person[] {
		return this.people.filter((person) => person.id !== this.id);
	}

	get namesById(): Map<string, string> {
		return new Map(this.people.map((person) => [person.id, person.name]));
	}

	// Oldest first, also those that have ended.
	get marriageCertificateIds(): string[] {
		return (this.person?.history ?? []).flatMap((status) =>
			status.$type === 'Married' ? [status.marriageCertificateId] : [],
		);
	}

	// The marriage a divorce would dissolve: the latest one, even if it is already dissolved,
	// so the API can say why it cannot be dissolved again.
	get latestMarriageCertificateId(): string | undefined {
		return this.marriageCertificateIds.at(-1);
	}

	// Set only while married: a child is registered under the marriage of the parents.
	get currentMarriageCertificateId(): string | undefined {
		return this.person?.maritalStatus.$type === 'Married'
			? this.person.maritalStatus.marriageCertificateId
			: undefined;
	}

	// Of any of this person's marriages.
	get children(): Person[] {
		return this.people.filter(
			(person) =>
				person.parentsMarriageCertificateId !== null &&
				this.marriageCertificateIds.includes(
					person.parentsMarriageCertificateId,
				),
		);
	}

	get minorChildren(): Person[] {
		return this.children.filter(
			(child) =>
				child.parentsMarriageCertificateId ===
					this.latestMarriageCertificateId &&
				child.age < adultAge &&
				child.maritalStatus.$type !== 'Deceased',
		);
	}

	// Whom the marriage of the open form is about besides this person.
	private get spouseId(): string | undefined {
		if (this.form?.kind === 'marriage') {
			return this.form.partnerId;
		}
		return this.person?.history
			.flatMap((status) =>
				status.$type === 'Married' ? [status.spouseId] : [],
			)
			.at(-1);
	}

	get witnessCandidates(): Person[] {
		return this.others.filter(
			(person) =>
				person.id !== this.spouseId &&
				person.age >= adultAge &&
				person.maritalStatus.$type !== 'Deceased',
		);
	}

	getFieldErrors(field: string): string[] {
		return this.problem?.errors?.[field] ?? [];
	}

	// The problem without what the open form shows next to its fields.
	get remainingProblem(): ProblemDetails | undefined {
		const fields = this.form?.fields ?? [];
		return (
			this.problem && {
				...this.problem,
				errors: Object.fromEntries(
					Object.entries(this.problem.errors ?? {}).filter(
						([field]) => !fields.includes(field),
					),
				),
			}
		);
	}

	toggleEvent(index: number): void {
		if (!this.openEvents.delete(index)) {
			this.openEvents.add(index);
		}
	}

	open(kind: CertificateKind): void {
		this.form = new CertificateFormStore(kind, this.minorChildren);
		this.problem = undefined;
	}

	close(): void {
		this.form = undefined;
		this.problem = undefined;
	}

	async load(): Promise<void> {
		const [result, events] = await Promise.all([
			listPeople(),
			listPersonEvents(this.id),
		]);
		runInAction(() => {
			this.events = events;
			if (result.ok) {
				this.people = result.value.people;
				if (this.person === undefined) {
					this.problem = { title: 'Person not found.' /* LOC */ };
				}
			} else {
				this.problem = result.problem;
			}
		});
	}

	// Who is the husband and who the wife follows this person's gender; the API decides
	// whether the partner can take the other role.
	private marry(form: CertificateFormStore): Promise<ApiResult<unknown>> {
		const isHusband = this.person?.gender === 'male';
		return registerMarriage({
			husbandId: isHusband ? this.id : form.partnerId,
			wifeId: isHusband ? form.partnerId : this.id,
			surnameOf: form.surnameOf,
			witnessIds: form.witnessItems,
		});
	}

	private divorce(
		form: CertificateFormStore,
		marriageCertificateId: string,
	): Promise<ApiResult<unknown>> {
		const request = {
			marriageCertificateId: marriageCertificateId,
			custody: [...form.custody].map(([childId, holder]) => ({
				childId,
				holder,
			})),
		};
		return registerDivorce(
			form.ground === 'agreement'
				? {
						...request,
						ground: 'agreement',
						witnessIds: form.witnessItems,
					}
				: {
						...request,
						ground: 'judgment',
						finalizedOn: form.finalizedOn || undefined,
					},
		);
	}

	private send(
		form: CertificateFormStore,
	): Promise<ApiResult<unknown>> | undefined {
		switch (form.kind) {
			case 'marriage':
				return form.partnerId === '' ? undefined : this.marry(form);
			case 'divorce':
				return this.latestMarriageCertificateId === undefined
					? undefined
					: this.divorce(form, this.latestMarriageCertificateId);
			case 'death':
				return registerDeath({
					deceasedId: this.id,
					diedOn: form.diedOn || undefined,
					place: form.place,
				});
			case 'child':
				return this.currentMarriageCertificateId === undefined
					? undefined
					: registerPerson({
							name: form.childName,
							age: form.childAge,
							gender: form.childGender,
							parentsMarriageCertificateId:
								this.currentMarriageCertificateId,
						});
		}
	}

	// A certificate can change more than this person (a spouse), so everyone is read again.
	// A problem leaves everyone as they were, and the form open.
	async submit(): Promise<void> {
		const response = this.form && this.send(this.form);
		if (response === undefined) {
			return;
		}
		this.busy = true;
		const result = await response;
		if (result.ok) {
			await this.load();
		}
		runInAction(() => {
			this.busy = false;
			if (result.ok) {
				this.close();
			} else {
				this.problem = result.problem;
			}
		});
	}
}
