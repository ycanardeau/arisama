import {
	type DivorceGroundDto,
	type MaritalStatus,
	type Witness,
} from '@/features/civil-registration/api/civilRegistrationApi';
import { EuiText } from '@elastic/eui';
import React from 'react';

const formatWitnesses = (witnesses: Witness[]): string =>
	`Witnesses: ${witnesses
		.map((witness) => `${witness.name} (${witness.age})`)
		.join(', ')}`; /* LOC */

const getGroundLines = (ground: DivorceGroundDto): string[] => {
	switch (ground.$type) {
		case 'Agreement':
			return [
				'By agreement' /* LOC */,
				formatWitnesses(ground.witnesses),
			];
		case 'Judgment':
			return [
				'By judgment' /* LOC */,
				`Final on ${ground.finalizedOn}` /* LOC */,
			];
	}
};

const getLines = (
	status: MaritalStatus,
	namesById: Map<string, string>,
): string[] => {
	switch (status.$type) {
		case 'Single':
		case 'Widowed':
			return [];
		case 'Married':
			return [
				`Surname of the ${status.surnameOf}` /* LOC */,
				formatWitnesses(status.witnesses),
			];
		case 'Divorced':
			return [
				...getGroundLines(status.ground),
				...status.custody.map(
					({ childId, holder }) =>
						`Custody of ${namesById.get(childId) ?? childId}: ${holder}` /* LOC */,
				),
			];
		case 'Deceased':
			return [
				`Died on ${status.diedOn}` /* LOC */,
				`In ${status.place}` /* LOC */,
			];
	}
};

interface CertificateItemsProps {
	status: MaritalStatus;
	namesById: Map<string, string>;
}

// What the certificate that led to a status said, one item a line.
export const CertificateItems = ({
	status,
	namesById,
}: CertificateItemsProps): React.ReactElement => {
	return (
		<EuiText size="xs">
			{getLines(status, namesById).map((line) => (
				<div key={line}>{line}</div>
			))}
		</EuiText>
	);
};
