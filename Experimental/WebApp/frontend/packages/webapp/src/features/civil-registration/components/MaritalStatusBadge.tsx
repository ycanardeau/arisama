import { type MaritalStatus } from '@/features/civil-registration/api/civilRegistrationApi';
import { EuiBadge } from '@elastic/eui';
import React from 'react';

type MaritalStatusName = MaritalStatus['$type'];

const colors: Record<MaritalStatusName, string> = {
	Single: 'hollow',
	Married: 'success',
	Divorced: 'warning',
	Widowed: 'default',
	Deceased: 'danger',
};

const prepositions: Record<MaritalStatusName, string> = {
	Single: '',
	Married: 'to',
	Divorced: 'from',
	Widowed: 'by the death of',
	Deceased: '',
};

interface MaritalStatusBadgeProps {
	status: MaritalStatus;
	namesById: Map<string, string>;
}

export const MaritalStatusBadge = ({
	status,
	namesById,
}: MaritalStatusBadgeProps): React.ReactElement => {
	const spouse =
		'spouseId' in status
			? (namesById.get(status.spouseId) ?? status.spouseId)
			: undefined;

	return (
		<EuiBadge color={colors[status.$type]}>
			{spouse === undefined
				? status.$type
				: `${status.$type} ${prepositions[status.$type]} ${spouse}`}
		</EuiBadge>
	);
};
