/**
 * Client HTTP minimal pour l'API REST.
 *
 * Il sera complété par le client généré depuis le contrat OpenAPI du serveur (src/generated/),
 * dès que les premiers endpoints existeront. Ce module garde alors la gestion commune :
 * cookie de session, erreurs au format Problem Details (RFC 9457).
 */

export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  errors?: Record<string, string[]>;
}

export class ApiError extends Error {
  readonly status: number;
  readonly problem: ProblemDetails | undefined;

  constructor(status: number, problem?: ProblemDetails) {
    super(problem?.title ?? `La requête a échoué (HTTP ${status})`);
    this.name = 'ApiError';
    this.status = status;
    this.problem = problem;
  }
}

export interface ApiClientOptions {
  /** Origine de l'API. Vide en développement : Vite relaie /api vers le serveur .NET. */
  baseUrl?: string;
  fetch?: typeof fetch;
}

export interface ApiClient {
  get<T>(path: string, init?: RequestInit): Promise<T>;
  post<T>(path: string, body?: unknown, init?: RequestInit): Promise<T>;
  put<T>(path: string, body?: unknown, init?: RequestInit): Promise<T>;
  delete<T = void>(path: string, init?: RequestInit): Promise<T>;
}

async function readProblem(response: Response): Promise<ProblemDetails | undefined> {
  const type = response.headers.get('content-type') ?? '';
  if (!type.includes('json')) return undefined;
  try {
    return (await response.json()) as ProblemDetails;
  } catch {
    return undefined;
  }
}

export function createApiClient({
  baseUrl = '',
  fetch: fetchFn = globalThis.fetch.bind(globalThis),
}: ApiClientOptions = {}): ApiClient {
  async function request<T>(method: string, path: string, body?: unknown, init?: RequestInit) {
    const headers = new Headers(init?.headers);
    headers.set('Accept', 'application/json');
    if (body !== undefined) headers.set('Content-Type', 'application/json');

    const response = await fetchFn(`${baseUrl}${path}`, {
      ...init,
      method,
      headers,
      // Cookie ASP.NET Identity (ADR-005 : mêmes règles d'authentification que le hub)
      credentials: 'include',
      body: body === undefined ? null : JSON.stringify(body),
    });

    if (!response.ok) {
      throw new ApiError(response.status, await readProblem(response));
    }
    if (response.status === 204) return undefined as T;
    return (await response.json()) as T;
  }

  return {
    get: (path, init) => request('GET', path, undefined, init),
    post: (path, body, init) => request('POST', path, body, init),
    put: (path, body, init) => request('PUT', path, body, init),
    delete: (path, init) => request('DELETE', path, undefined, init),
  };
}
