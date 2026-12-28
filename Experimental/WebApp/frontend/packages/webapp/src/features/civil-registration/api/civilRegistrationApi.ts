// The API of the CivilRegistration feature. The Vite dev server passes it on to WebApp.

export type Gender = 'male' | 'female';

// Whose surname a couple takes.
export type Spouse = 'husband' | 'wife';

export type DivorceGround = 'agreement' | 'judgment';

export type CustodyHolder = 'husband' | 'wife' | 'both';

// Named as they were when they signed.
export interface Witness {
	personId: string;
	name: string;
	age: number;
}

export interface Custody {
	childId: string;
	holder: CustodyHolder;
}

export type DivorceGroundDto =
	| { $type: 'Agreement'; witnesses: Witness[] }
	| { $type: 'Judgment'; finalizedOn: string };

// A status with how the person got there: what the certificate said.
export type MaritalStatus =
	| { $type: 'Single' }
	| {
			$type: 'Married';
			marriageCertificateId: string;
			atAge: number;
			spouseId: string;
			surnameOf: Spouse;
			witnesses: Witness[];
	  }
	| {
			$type: 'Divorced';
			divorceCertificateId: string;
			marriageCertificateId: string;
			atAge: number;
			spouseId: string;
			ground: DivorceGroundDto;
			custody: Custody[];
	  }
	| {
			$type: 'Widowed';
			deathCertificateId: string;
			marriageCertificateId: string;
			atAge: number;
			spouseId: string;
	  }
	| {
			$type: 'Deceased';
			deathCertificateId: string;
			atAge: number;
			diedOn: string;
			place: string;
	  };

export interface Person {
	id: string;
	name: string;
	gender: Gender;
	age: number;
	parentsMarriageCertificateId: string | null;
	maritalStatus: MaritalStatus;
	history: MaritalStatus[];
}

// Why a use case failed (code), and what is wrong with which item of the request (errors).
export interface ProblemDetails {
	title?: string;
	status?: number;
	code?: string;
	errors?: Record<string, string[]>;
}

export type ApiResult<T> =
	{ ok: true; value: T } | { ok: false; problem: ProblemDetails };

const readProblem = async (response: Response): Promise<ProblemDetails> => {
	const text = await response.text();
	if (text.length > 0) {
		try {
			return JSON.parse(text) as ProblemDetails;
		} catch {
			// Not JSON: fall through to the status line.
		}
	}
	return { title: response.statusText, status: response.status };
};

const send = async <T>(
	method: 'GET' | 'POST',
	path: string,
	body?: unknown,
): Promise<ApiResult<T>> => {
	const response = await fetch(`/civil-registration${path}`, {
		method: method,
		headers:
			body === undefined
				? undefined
				: { 'Content-Type': 'application/json' },
		body: body === undefined ? undefined : JSON.stringify(body),
	});

	return response.ok
		? { ok: true, value: (await response.json()) as T }
		: { ok: false, problem: await readProblem(response) };
};

export const listPeople = (): Promise<ApiResult<{ people: Person[] }>> =>
	send('GET', '/people');

// An event in the JSON it is stored in, to look at and not to work with.
export type StoredEvent = Record<string, unknown>;

export interface PersonEvents {
	// Oldest first, one for each status in the person's history.
	events: StoredEvent[];
}

export const listPersonEvents = (
	id: string,
): Promise<ApiResult<PersonEvents>> => send('GET', `/people/${id}/events`);

export interface Created {
	id: string;
}

// The items of the requests below can be missing: the API answers with every one that is.
export const registerPerson = (request: {
	name: string;
	age: number | undefined;
	gender: Gender;
	parentsMarriageCertificateId?: string;
}): Promise<ApiResult<Created>> => send('POST', '/people', request);

export const registerMarriage = (request: {
	husbandId: string;
	wifeId: string;
	surnameOf: Spouse | undefined;
	witnessIds: (string | null)[];
}): Promise<ApiResult<Created>> =>
	send('POST', '/marriage-certificates', request);

// An agreement needs witnesses, a judgment the date it became final, and either one the custody
// of every minor child.
export type DivorceRequest = {
	marriageCertificateId: string;
	custody: Custody[];
} & (
	| { ground: 'agreement'; witnessIds: (string | null)[] }
	| { ground: 'judgment'; finalizedOn: string | undefined }
);

export const registerDivorce = (
	request: DivorceRequest,
): Promise<ApiResult<Created>> =>
	send('POST', '/divorce-certificates', request);

export const registerDeath = (request: {
	deceasedId: string;
	diedOn: string | undefined;
	place: string;
}): Promise<ApiResult<Created>> => send('POST', '/death-certificates', request);
