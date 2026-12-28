import { type ProblemDetails } from '@/features/civil-registration/api/civilRegistrationApi';
import { EuiCallOut, EuiText } from '@elastic/eui';
import React from 'react';

const messages: Record<string, string> = {
	changedMeanwhile:
		'Somebody this is about has changed meanwhile. Try again.' /* LOC */,
	custodyRequired: 'The custody of every minor child is needed.' /* LOC */,
	diedInTheFuture: 'A death cannot be in the future.' /* LOC */,
	finalizedInTheFuture: 'The judgment is not final yet.' /* LOC */,
	ineligibleHusband: 'This person cannot be the husband.' /* LOC */,
	ineligibleWitnesses: 'Not everyone chosen can be a witness.' /* LOC */,
	ineligibleWife: 'This person cannot be the wife.' /* LOC */,
	invalidItems: 'Some items are missing or invalid.' /* LOC */,
	invalidMaritalState: 'Not allowed in the current marital status.' /* LOC */,
	notEnoughWitnesses: 'There are not enough witnesses.' /* LOC */,
	notFound: 'Not found.' /* LOC */,
	notMarriageable:
		'One of them is not of marriageable age (18 for a man, 16 for a woman).' /* LOC */,
	notMinorChildren:
		'Custody is only for minor children of the marriage.' /* LOC */,
	sameIndividual: 'A person cannot marry themselves.' /* LOC */,
	sameSexMarriage:
		'Two people of the same sex cannot marry in Japan.' /* LOC */,
};

interface ProblemCallOutProps {
	problem: ProblemDetails;
}

// Says why the API refused, with its status and code, and what is wrong with each item.
export const ProblemCallOut = ({
	problem,
}: ProblemCallOutProps): React.ReactElement => {
	const { code, errors, status, title } = problem;
	const message = code === undefined ? undefined : messages[code];

	return (
		<EuiCallOut
			title={message ?? title ?? 'Error' /* LOC */}
			color="danger"
			iconType="error"
		>
			<EuiText size="s">
				{status !== undefined && (
					<p>
						<code>{[status, code].filter(Boolean).join(' ')}</code>
					</p>
				)}
				{errors && Object.keys(errors).length > 0 && (
					<ul>
						{Object.entries(errors).flatMap(([item, messages]) =>
							messages.map((message) => (
								<li key={`${item}:${message}`}>
									<code>{item}</code>: {message}
								</li>
							)),
						)}
					</ul>
				)}
			</EuiText>
		</EuiCallOut>
	);
};
