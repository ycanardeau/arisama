import {
	type CustodyHolder,
	type DivorceGround,
	type Gender,
	type Person,
	type Spouse,
} from '@/features/civil-registration/api/civilRegistrationApi';
import { makeAutoObservable } from 'mobx';

export type CertificateKind = 'marriage' | 'divorce' | 'death' | 'child';

// What is typed into the open form. A new form starts empty.
export class CertificateFormStore {
	partnerId = '';
	surnameOf: Spouse | undefined = undefined;
	witnessIds = ['', ''];
	ground: DivorceGround = 'agreement';
	finalizedOn = '';
	custody = new Map<string, CustodyHolder>();
	diedOn = '';
	place = '';
	childName = '';
	childAge: number | undefined = 0;
	childGender: Gender = 'male';

	readonly kind: CertificateKind;

	// The children whose custody a divorce has to decide.
	readonly minorChildren: Person[];

	constructor(kind: CertificateKind, minorChildren: Person[]) {
		this.kind = kind;
		this.minorChildren = minorChildren;
		// No decorators: the Vite dev server serves them untransformed, and browsers do not run them yet.
		makeAutoObservable(this, { kind: false, minorChildren: false });
	}

	get hasWitnesses(): boolean {
		return (
			this.kind === 'marriage' ||
			(this.kind === 'divorce' && this.ground === 'agreement')
		);
	}

	get witnessItems(): (string | null)[] {
		return this.witnessIds.map((id) => id || null);
	}

	// The partner is no longer one of the choices for a witness.
	setPartnerId(id: string): void {
		this.partnerId = id;
		this.witnessIds = this.witnessIds.map((witnessId) =>
			witnessId === id ? '' : witnessId,
		);
	}

	// The fields that show their own errors; the rest of a problem goes above the form.
	get fields(): string[] {
		const witnessFields = this.hasWitnesses
			? this.witnessIds.map((_, i) => `witnessIds[${i}]`)
			: [];

		switch (this.kind) {
			case 'marriage':
				return ['surnameOf', ...witnessFields];
			case 'divorce':
				return [
					...witnessFields,
					...(this.ground === 'judgment' ? ['finalizedOn'] : []),
					...this.minorChildren.map((child) => `custody.${child.id}`),
				];
			case 'death':
				return ['diedOn', 'place'];
			case 'child':
				return ['name', 'age', 'gender'];
		}
	}
}
