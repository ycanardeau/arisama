import {
	EuiHeader,
	EuiHeaderLink,
	EuiHeaderLinks,
	EuiHeaderSectionItem,
	EuiTitle,
} from '@elastic/eui';
import React from 'react';

export const Header = (): React.ReactElement => {
	return (
		<EuiHeader
			position="fixed"
			sections={[
				{
					items: [
						<EuiHeaderSectionItem key="title">
							<EuiTitle size="xs">
								<h1>Marital status{/* LOC */}</h1>
							</EuiTitle>
						</EuiHeaderSectionItem>,
					],
				},
				{
					items: [
						<EuiHeaderLinks key="links">
							<EuiHeaderLink
								href="https://github.com/ycanardeau/arisama"
								target="_blank"
								iconType="logoGithub"
							>
								Arisama
							</EuiHeaderLink>
						</EuiHeaderLinks>,
					],
				},
			]}
		/>
	);
};
