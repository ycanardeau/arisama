import {
	type ApiResult,
	type MaritalStatus,
	type PersonEvents,
} from '@/features/civil-registration/api/civilRegistrationApi';
import { CertificateItems } from '@/features/civil-registration/components/CertificateItems';
import { CertificatePanel } from '@/features/civil-registration/components/CertificatePanel';
import { MaritalStatusBadge } from '@/features/civil-registration/components/MaritalStatusBadge';
import { ProblemCallOut } from '@/features/civil-registration/components/ProblemCallOut';
import { PersonDetailsStore } from '@/features/civil-registration/stores/PersonDetailsStore';
import {
	EuiBasicTable,
	type EuiBasicTableColumn,
	EuiButtonEmpty,
	EuiCodeBlock,
	EuiLink,
	EuiSpacer,
	EuiText,
	EuiTitle,
} from '@elastic/eui';
import { observer } from 'mobx-react-lite';
import React from 'react';
import { useNavigate, useParams } from 'react-router-dom';

interface HistoryItem {
	index: number;
	status: MaritalStatus;
}

interface EventJsonProps {
	events: ApiResult<PersonEvents>;
	// Counted from 1, as in the history.
	index: number;
}

const EventJson = ({ events, index }: EventJsonProps): React.ReactElement => {
	return (
		<div style={{ width: '100%' }}>
			{events.ok ? (
				<EuiCodeBlock
					language="json"
					fontSize="s"
					paddingSize="m"
					isCopyable
				>
					{JSON.stringify(events.value.events[index - 1], null, 2)}
				</EuiCodeBlock>
			) : (
				<ProblemCallOut problem={events.problem} />
			)}
		</div>
	);
};

interface PersonDetailsProps {
	store: PersonDetailsStore;
}

const PersonDetails = observer(
	({ store }: PersonDetailsProps): React.ReactElement => {
		const { events, person } = store;

		if (person === undefined) {
			return store.problem ? (
				<ProblemCallOut problem={store.problem} />
			) : (
				<></>
			);
		}

		const historyColumns: EuiBasicTableColumn<HistoryItem>[] = [
			{ field: 'index', name: '#', width: '48px' },
			{
				name: 'Status' /* LOC */,
				render: (item: HistoryItem): React.ReactNode => (
					<MaritalStatusBadge
						status={item.status}
						namesById={store.namesById}
					/>
				),
			},
			{
				name: 'At age' /* LOC */,
				width: '80px',
				render: (item: HistoryItem): React.ReactNode =>
					'atAge' in item.status ? item.status.atAge : '',
			},
			{
				name: 'Certificate' /* LOC */,
				width: '45%',
				render: (item: HistoryItem): React.ReactNode => (
					<CertificateItems
						status={item.status}
						namesById={store.namesById}
					/>
				),
			},
			{
				name: 'Event' /* LOC */,
				width: '100px',
				render: (item: HistoryItem): React.ReactNode => {
					const isOpen = store.openEvents.has(item.index);
					return (
						<EuiButtonEmpty
							size="xs"
							flush="left"
							iconType={isOpen ? 'arrowDown' : 'arrowRight'}
							aria-expanded={isOpen}
							aria-label={`JSON of event ${item.index}` /* LOC */}
							onClick={(): void => store.toggleEvent(item.index)}
						>
							JSON
						</EuiButtonEmpty>
					);
				},
			},
		];

		// Newest first, numbered from the first status.
		const history = person.history
			.map((status, index) => ({ index: index + 1, status: status }))
			.reverse();

		const eventsByIndex = Object.fromEntries(
			events === undefined
				? []
				: [...store.openEvents].map((index) => [
						index,
						<EventJson key={index} events={events} index={index} />,
					]),
		);

		return (
			<>
				<EuiTitle size="l">
					<h1>{person.name}</h1>
				</EuiTitle>
				<EuiText color="subdued">
					<p>
						{person.gender === 'male' ? 'Male' : 'Female' /* LOC */}
						, age {person.age} ·{' '}
						<MaritalStatusBadge
							status={person.maritalStatus}
							namesById={store.namesById}
						/>
					</p>
					{store.children.length > 0 && (
						<p>
							Children:{/* LOC */}{' '}
							{store.children.map((child, i) => (
								<React.Fragment key={child.id}>
									{i > 0 && ', '}
									<EuiLink href={`#/people/${child.id}`}>
										{child.name} ({child.age})
									</EuiLink>
								</React.Fragment>
							))}
						</p>
					)}
				</EuiText>
				<EuiSpacer />

				<CertificatePanel store={store} />
				<EuiSpacer />

				<EuiTitle size="s">
					<h2>History{/* LOC */}</h2>
				</EuiTitle>
				<EuiBasicTable
					tableCaption="Marital status history" /* LOC */
					items={history}
					itemId="index"
					columns={historyColumns}
					itemIdToExpandedRowMap={eventsByIndex}
				/>
			</>
		);
	},
);

interface PersonDetailsViewProps {
	id: string;
}

const PersonDetailsView = ({
	id,
}: PersonDetailsViewProps): React.ReactElement => {
	const [store] = React.useState(() => new PersonDetailsStore(id));

	React.useEffect(() => {
		void store.load();
	}, [store]);

	return <PersonDetails store={store} />;
};

// The route keeps this page mounted from one person to the next, so the key gives each person
// a store of their own.
const PersonDetailsPage = (): React.ReactElement => {
	const { id = '' } = useParams();
	const navigate = useNavigate();

	return (
		<>
			<EuiButtonEmpty
				iconType="arrowLeft"
				flush="left"
				href="#/people"
				onClick={async (e: React.MouseEvent): Promise<void> => {
					e.preventDefault();
					await navigate('/people');
				}}
			>
				People{/* LOC */}
			</EuiButtonEmpty>
			<EuiSpacer size="s" />
			<PersonDetailsView key={id} id={id} />
		</>
	);
};

export default PersonDetailsPage;
