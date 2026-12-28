import React, { lazy } from 'react';
import { Navigate, Route, Routes } from 'react-router-dom';

const PeopleIndexPage = lazy(
	() => import('@/features/civil-registration/components/PeopleIndexPage'),
);
const PersonDetailsPage = lazy(
	() => import('@/features/civil-registration/components/PersonDetailsPage'),
);

export const AppRoutes = (): React.ReactElement => {
	return (
		<Routes>
			<Route path="" element={<Navigate to="/people" />} />
			<Route
				path="people/*"
				element={
					<Routes>
						<Route path="" element={<PeopleIndexPage />} />
						<Route path=":id" element={<PersonDetailsPage />} />
					</Routes>
				}
			/>
		</Routes>
	);
};
