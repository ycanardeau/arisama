// An empty number field has no age, rather than NaN.
export const parseAge = (value: string): number | undefined =>
	value === '' ? undefined : Number(value);
