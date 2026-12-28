import {
	type Gender,
	type Person,
	type ProblemDetails,
	listPeople,
	registerPerson,
} from '@/features/civil-registration/api/civilRegistrationApi';
import { makeAutoObservable, runInAction } from 'mobx';

export class PeopleIndexStore {
	people: Person[] = [];
	name = '';
	age: number | undefined = 18;
	gender: Gender = 'male';
	problem: ProblemDetails | undefined = undefined;
	submitting = false;

	constructor() {
		// No decorators: the Vite dev server serves them untransformed, and browsers do not run them yet.
		makeAutoObservable(this, {}, { autoBind: true });
	}

	get namesById(): Map<string, string> {
		return new Map(this.people.map((person) => [person.id, person.name]));
	}

	async load(): Promise<void> {
		const result = await listPeople();
		runInAction(() => {
			if (result.ok) {
				this.people = result.value.people;
			} else {
				this.problem = result.problem;
			}
		});
	}

	// Returns the ID of the registered person, or undefined after showing the problem.
	async register(): Promise<string | undefined> {
		this.submitting = true;
		const result = await registerPerson({
			name: this.name,
			age: this.age,
			gender: this.gender,
		});
		return runInAction(() => {
			this.submitting = false;
			if (!result.ok) {
				this.problem = result.problem;
				return undefined;
			}
			this.problem = undefined;
			this.name = '';
			return result.value.id;
		});
	}
}
