import {
	type CustodyHolder,
	type DivorceGround,
	type Gender,
	type Spouse,
} from '@/features/civil-registration/api/civilRegistrationApi';
import { ProblemCallOut } from '@/features/civil-registration/components/ProblemCallOut';
import { parseAge } from '@/features/civil-registration/components/parseAge';
import {
	type CertificateFormStore,
	type CertificateKind,
} from '@/features/civil-registration/stores/CertificateFormStore';
import { type PersonDetailsStore } from '@/features/civil-registration/stores/PersonDetailsStore';
import {
	EuiButton,
	EuiButtonEmpty,
	EuiFieldNumber,
	EuiFieldText,
	EuiFlexGroup,
	EuiFlexItem,
	EuiForm,
	EuiFormRow,
	EuiPanel,
	EuiSelect,
	EuiSpacer,
	EuiTitle,
} from '@elastic/eui';
import { runInAction } from 'mobx';
import { observer } from 'mobx-react-lite';
import React from 'react';

const surnameOptions = [
	{ value: '', text: 'Choose whose surname' /* LOC */ },
	{ value: 'husband', text: "The husband's" /* LOC */ },
	{ value: 'wife', text: "The wife's" /* LOC */ },
];

const groundOptions = [
	{ value: 'agreement', text: 'Agreement' /* LOC */ },
	{ value: 'judgment', text: 'Judgment' /* LOC */ },
];

const custodyOptions = [
	{ value: '', text: 'Choose who has custody' /* LOC */ },
	{ value: 'husband', text: 'Husband' /* LOC */ },
	{ value: 'wife', text: 'Wife' /* LOC */ },
	{ value: 'both', text: 'Both' /* LOC */ },
];

const genderOptions = [
	{ value: 'male', text: 'Male' /* LOC */ },
	{ value: 'female', text: 'Female' /* LOC */ },
];

const titles: Record<CertificateKind, string> = {
	marriage: 'Marriage' /* LOC */,
	divorce: 'Divorce' /* LOC */,
	death: 'Death' /* LOC */,
	child: 'Child' /* LOC */,
};

interface FieldProps {
	store: PersonDetailsStore;
	// The name the API reports a problem with it by.
	name: string;
	label: string;
	children: React.ReactElement;
}

const Field = observer(
	({ store, name, label, children }: FieldProps): React.ReactElement => {
		const errors = store.getFieldErrors(name);

		return (
			<EuiFormRow
				label={label}
				isInvalid={errors.length > 0}
				error={errors}
			>
				{children}
			</EuiFormRow>
		);
	},
);

interface FormProps {
	store: PersonDetailsStore;
	form: CertificateFormStore;
}

const WitnessFields = observer(
	({ store, form }: FormProps): React.ReactElement => {
		const witnessOptions = [
			{ value: '', text: 'Choose a witness' /* LOC */ },
			...store.witnessCandidates.map((person) => ({
				value: person.id,
				text: `${person.name} (${person.age})`,
			})),
		];

		return (
			<>
				{form.witnessIds.map((witnessId, i) => (
					<Field
						key={i}
						store={store}
						name={`witnessIds[${i}]`}
						label={`Witness ${i + 1}` /* LOC */}
					>
						<EuiSelect
							options={witnessOptions}
							value={witnessId}
							onChange={(e): void => {
								runInAction(() => {
									form.witnessIds[i] = e.target.value;
								});
							}}
						/>
					</Field>
				))}
			</>
		);
	},
);

const MarriageFields = observer(
	({ store, form }: FormProps): React.ReactElement => {
		const partnerOptions = [
			{ value: '', text: 'Choose a partner' /* LOC */ },
			...store.others.map((person) => ({
				value: person.id,
				text: `${person.name} (${person.gender}, ${person.age})`,
			})),
		];

		return (
			<>
				<EuiFormRow label="Partner" /* LOC */>
					<EuiSelect
						options={partnerOptions}
						value={form.partnerId}
						onChange={(e): void => {
							form.setPartnerId(e.target.value);
						}}
					/>
				</EuiFormRow>
				<Field store={store} name="surnameOf" label="Surname" /* LOC */>
					<EuiSelect
						options={surnameOptions}
						value={form.surnameOf ?? ''}
						onChange={(e): void => {
							runInAction(() => {
								form.surnameOf =
									e.target.value === ''
										? undefined
										: (e.target.value as Spouse);
							});
						}}
					/>
				</Field>
				<WitnessFields store={store} form={form} />
			</>
		);
	},
);

// The ground decides the items: witnesses for an agreement, a date for a judgment. A minor child
// adds one more, whatever the ground.
const DivorceFields = observer(
	({ store, form }: FormProps): React.ReactElement => {
		return (
			<>
				<EuiFormRow label="Ground" /* LOC */>
					<EuiSelect
						options={groundOptions}
						value={form.ground}
						onChange={(e): void => {
							runInAction(() => {
								form.ground = e.target.value as DivorceGround;
								store.problem = undefined;
							});
						}}
					/>
				</EuiFormRow>
				{form.ground === 'agreement' ? (
					<WitnessFields store={store} form={form} />
				) : (
					<Field
						store={store}
						name="finalizedOn"
						label="Final on" /* LOC */
					>
						<EuiFieldText
							type="date"
							value={form.finalizedOn}
							onChange={(e): void => {
								runInAction(() => {
									form.finalizedOn = e.target.value;
								});
							}}
						/>
					</Field>
				)}
				{form.minorChildren.map((child) => (
					<Field
						key={child.id}
						store={store}
						name={`custody.${child.id}`}
						label={
							`Custody of ${child.name} (${child.age})` /* LOC */
						}
					>
						<EuiSelect
							options={custodyOptions}
							value={form.custody.get(child.id) ?? ''}
							onChange={(e): void => {
								runInAction(() => {
									if (e.target.value === '') {
										form.custody.delete(child.id);
									} else {
										form.custody.set(
											child.id,
											e.target.value as CustodyHolder,
										);
									}
								});
							}}
						/>
					</Field>
				))}
			</>
		);
	},
);

const DeathFields = observer(
	({ store, form }: FormProps): React.ReactElement => {
		return (
			<>
				<Field store={store} name="diedOn" label="Died on" /* LOC */>
					<EuiFieldText
						type="date"
						value={form.diedOn}
						onChange={(e): void => {
							runInAction(() => {
								form.diedOn = e.target.value;
							});
						}}
					/>
				</Field>
				<Field store={store} name="place" label="Place" /* LOC */>
					<EuiFieldText
						value={form.place}
						onChange={(e): void => {
							runInAction(() => {
								form.place = e.target.value;
							});
						}}
					/>
				</Field>
			</>
		);
	},
);

const ChildFields = observer(
	({ store, form }: FormProps): React.ReactElement => {
		return (
			<>
				<Field store={store} name="name" label="Name" /* LOC */>
					<EuiFieldText
						value={form.childName}
						onChange={(e): void => {
							runInAction(() => {
								form.childName = e.target.value;
							});
						}}
					/>
				</Field>
				<Field store={store} name="age" label="Age" /* LOC */>
					<EuiFieldNumber
						value={form.childAge ?? ''}
						onChange={(e): void => {
							runInAction(() => {
								form.childAge = parseAge(e.target.value);
							});
						}}
					/>
				</Field>
				<Field store={store} name="gender" label="Gender" /* LOC */>
					<EuiSelect
						options={genderOptions}
						value={form.childGender}
						onChange={(e): void => {
							runInAction(() => {
								form.childGender = e.target.value as Gender;
							});
						}}
					/>
				</Field>
			</>
		);
	},
);

const fieldsByKind: Record<CertificateKind, React.ComponentType<FormProps>> = {
	marriage: MarriageFields,
	divorce: DivorceFields,
	death: DeathFields,
	child: ChildFields,
};

const CertificateForm = observer(
	({ store, form }: FormProps): React.ReactElement => {
		const Fields = fieldsByKind[form.kind];

		return (
			<EuiForm
				component="form"
				onSubmit={(e): void => {
					e.preventDefault();
					void store.submit();
				}}
			>
				{store.remainingProblem && (
					<>
						<ProblemCallOut problem={store.remainingProblem} />
						<EuiSpacer size="m" />
					</>
				)}
				<Fields store={store} form={form} />
				<EuiSpacer size="m" />
				<EuiFlexGroup responsive={false} gutterSize="s">
					<EuiFlexItem grow={false}>
						<EuiButton
							type="submit"
							fill
							isLoading={store.busy}
							isDisabled={
								form.kind === 'marriage' &&
								form.partnerId === ''
							}
						>
							Register{/* LOC */}
						</EuiButton>
					</EuiFlexItem>
					<EuiFlexItem grow={false}>
						<EuiButtonEmpty onClick={store.close}>
							Cancel{/* LOC */}
						</EuiButtonEmpty>
					</EuiFlexItem>
				</EuiFlexGroup>
			</EuiForm>
		);
	},
);

interface CertificatePanelProps {
	store: PersonDetailsStore;
}

// Each button opens the form of a certificate. They stay enabled whatever the current status: the
// API decides what is allowed, and the problem it answers with is the point of the sample. Only a
// divorce needs a marriage to dissolve, and a child one to be registered under.
export const CertificatePanel = observer(
	({ store }: CertificatePanelProps): React.ReactElement => {
		const isDisabled: Record<CertificateKind, boolean> = {
			marriage: false,
			divorce: store.latestMarriageCertificateId === undefined,
			death: false,
			child: store.currentMarriageCertificateId === undefined,
		};

		return (
			<EuiPanel hasBorder>
				<EuiTitle size="s">
					<h2>Register{/* LOC */}</h2>
				</EuiTitle>
				<EuiSpacer size="m" />
				<EuiFlexGroup gutterSize="s" responsive={false} wrap>
					{(Object.keys(titles) as CertificateKind[]).map((kind) => (
						<EuiFlexItem grow={false} key={kind}>
							<EuiButton
								color={kind === 'death' ? 'danger' : 'primary'}
								fill={store.form?.kind === kind}
								aria-pressed={store.form?.kind === kind}
								onClick={(): void => store.open(kind)}
								isDisabled={store.busy || isDisabled[kind]}
							>
								{titles[kind]}
							</EuiButton>
						</EuiFlexItem>
					))}
				</EuiFlexGroup>
				{store.form && (
					<>
						<EuiSpacer size="l" />
						<CertificateForm store={store} form={store.form} />
					</>
				)}
			</EuiPanel>
		);
	},
);
