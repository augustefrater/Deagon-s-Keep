import { vi } from 'vitest';

type Handler = (body: unknown, init: RequestInit) => [number, unknown?];

/**
 * Faux serveur REST : remplace `fetch` et répond selon « MÉTHODE /chemin ».
 * Une route absente répond 404, pour qu'un appel inattendu se voie dans le test.
 */
export function stubServer(routes: Record<string, Handler>) {
  const fetchMock = vi.fn<typeof fetch>((input, init = {}) => {
    const url = typeof input === 'string' ? input : input instanceof URL ? input.href : input.url;
    const key = `${init.method ?? 'GET'} ${new URL(url, 'http://localhost').pathname}`;
    const body: unknown = typeof init.body === 'string' ? JSON.parse(init.body) : undefined;
    const [status, payload] = routes[key]?.(body, init) ?? [404];
    return Promise.resolve(
      new Response(payload === undefined ? null : JSON.stringify(payload), {
        status,
        headers: { 'content-type': 'application/json' },
      }),
    );
  });
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

export const account = { id: 'u1', email: 'ysolde@exemple.fr', displayName: 'Ysolde' };

export function tokens(suffix = '1', expiresIn = 900) {
  return {
    tokenType: 'Bearer',
    accessToken: `access-${suffix}`,
    expiresIn,
    refreshToken: `refresh-${suffix}`,
  };
}
