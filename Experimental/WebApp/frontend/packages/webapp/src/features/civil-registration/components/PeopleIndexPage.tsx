import {
	type Gender,
	type Person,
} from '@/features/civil-registration/api/civilRegistrationApi';
import { MaritalStatusBadge } from '@/features/civil-registration/components/MaritalStatusBadge';
import { ProblemCallOut } from '@/features/civil-registration/components/ProblemCallOut';
import { parseAge } from '@/features/civil-registration/components/parseAge';
import { PeopleIndexStore } from '@/features/civil-registration/stores/PeopleIndexStore';
import {
	EuiBasicTable,
	type EuiBasicTableColumn,
	EuiButton,
	EuiFieldNumber,
	EuiFieldText,
	EuiFlexGroup,
	EuiFlexItem,
	EuiForm,
	EuiFormRow,
	EuiLink,
	EuiPanel,
	EuiSelect,
	EuiSpacer,
	EuiTitle,
} from '@elastic/eui';
import { runInAction } from 'mobx';
import { observer } from 'mobx-react-lite';
import React from 'react';
import { useNavigate } from 'react-router-dom';

const genderOptions = [
	{ value: 'male', text: 'Male' /* LOC */ },
	{ value: 'female', text: 'Female' /* LOC */ },
];

interface PersonRegisterFormProps {
	store: PeopleIndexStore;
	onRegistered: (id: string) => void;
}

const PersonRegisterForm = observer(
	({ store, onRegistered }: PersonRegisterFormProps): React.ReactElement => {
		return (
			<EuiForm
				component="form"
				onSubmit={async (e): Promise<void> => {
					e.preventDefault();
					const id = await store.register();
					if (id !== undefined) {
						onRegistered(id);
					}
				}}
			>
				<EuiFlexGroup alignItems="flexEnd">
					<EuiFlexItem>
						<EuiFormRow label="Name" /* LOC */>
							<EuiFieldText
								value={store.name}
								onChange={(e): void => {
									runInAction(() => {
										store.name = e.target.value;
									});
								}}
							/>
						</EuiFormRow>
					</EuiFlexItem>
					<EuiFlexItem grow={false}>
						<EuiFormRow label="Age" /* LOC */>
							<EuiFieldNumber
								value={store.age ?? ''}
								onChange={(e): void => {
									runInAction(() => {
										store.age = parseAge(e.target.value);
									});
								}}
							/>
						</EuiFormRow>
					</EuiFlexItem>
					<EuiFlexItem grow={false}>
						<EuiFormRow label="Gender" /* LOC */>
							<EuiSelect
								options={genderOptions}
								value={store.gender}
								onChange={(e): void => {
									runInAction(() => {
										store.gender = e.target.value as Gender;
									});
								}}
							/>
						</EuiFormRow>
					</EuiFlexItem>
					<EuiFlexItem grow={false}>
						<EuiFormRow hasEmptyLabelSpace>
							<EuiButton
								type="submit"
								fill
								isLoading={store.submitting}
							>
								Register{/* LOC */}
							</EuiButton>
						</EuiFormRow>
					</EuiFlexItem>
				</EuiFlexGroup>
			</EuiForm>
		);
	},
);

const PeopleIndexPage = observer((): React.ReactElement => {
	const [store] = React.useState(() => new PeopleIndexStore());
	const navigate = useNavigate();

	React.useEffect(() => {
		void store.load();
	}, [store]);

	const openPerson = React.useCallback(
		async (id: string): Promise<void> => {
			await navigate(`/people/${id}`);
		},
		[navigate],
	);

	const columns: EuiBasicTableColumn<Person>[] = [
		{
			name: 'Name' /* LOC */,
			render: (person: Person): React.ReactNode => (
				<EuiLink
					href={`#/people/${person.id}`}
					onClick={async (e): Promise<void> => {
						e.preventDefault();
						await openPerson(person.id);
					}}
				>
					{person.name}
				</EuiLink>
			),
		},
		{ field: 'age', name: 'Age' /* LOC */, width: '80px' },
		{ field: 'gender', name: 'Gender' /* LOC */, width: '100px' },
		{
			name: 'Status' /* LOC */,
			render: (person: Person): React.ReactNode => (
				<MaritalStatusBadge
					status={person.maritalStatus}
					namesById={store.namesById}
				/>
			),
		},
	];

	return (
		<>
			<EuiTitle size="l">
				<h1>People{/* LOC */}</h1>
			</EuiTitle>
			<EuiSpacer />

			<EuiPanel hasBorder>
				<EuiTitle size="s">
					<h2>Register a person{/* LOC */}</h2>
				</EuiTitle>
				<EuiSpacer size="m" />
				<PersonRegisterForm store={store} onRegistered={openPerson} />
				{store.problem && (
					<>
						<EuiSpacer size="m" />
						<ProblemCallOut problem={store.problem} />
					</>
				)}
			</EuiPanel>
			<EuiSpacer />

			<EuiBasicTable
				tableCaption="People" /* LOC */
				items={store.people}
				itemId="id"
				columns={columns}
				noItemsMessage="Nobody is registered yet." /* LOC */
			/>
		</>
	);
});

export default PeopleIndexPage;
