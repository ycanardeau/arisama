import { AppRoutes } from '@/AppRoutes';
import { Header } from '@/features/header/components/Header';
import { EuiPageTemplate, EuiProvider } from '@elastic/eui';
import createCache from '@emotion/cache';
import React from 'react';
import { HashRouter } from 'react-router-dom';

// https://elastic.github.io/eui/#/utilities/provider
const euiCache = createCache({
	key: 'eui',
	container: document.querySelector('meta[name="eui-style-insert"]') as Node,
});
euiCache.compat = true;

const App = (): React.ReactElement => {
	return (
		<HashRouter>
			<EuiProvider colorMode="dark" cache={euiCache}>
				<Header />
				<EuiPageTemplate panelled restrictWidth>
					<EuiPageTemplate.Section>
						<React.Suspense fallback={null}>
							<AppRoutes />
						</React.Suspense>
					</EuiPageTemplate.Section>
				</EuiPageTemplate>
			</EuiProvider>
		</HashRouter>
	);
};

export default App;
