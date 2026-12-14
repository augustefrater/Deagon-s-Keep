import { describe, expect, it, vi } from 'vitest';

import { ApiError, createApiClient } from './api-client.ts';

function jsonResponse(status: number, body: unknown, contentType = 'application/json') {
  return new Response(body === undefined ? null : JSON.stringify(body), {
    status,
    headers: { 'content-type': contentType },
  });
}

describe('createApiClient', () => {
  it('envoie le cookie de session et décode le JSON', async () => {
    const fetchMock = vi.fn<typeof fetch>().mockResolvedValue(jsonResponse(200, { id: 'c1' }));
    const api = createApiClient({ baseUrl: 'https://api.test', fetch: fetchMock });

    await expect(api.get('/api/campaigns/c1')).resolves.toEqual({ id: 'c1' });

    const [url, init] = fetchMock.mock.calls[0]!;
    expect(url).toBe('https://api.test/api/campaigns/c1');
    expect(init?.credentials).toBe('include');
    expect(init?.method).toBe('GET');
  });

  it('sérialise le corps des requêtes POST', async () => {
    const fetchMock = vi.fn<typeof fetch>().mockResolvedValue(jsonResponse(201, { ok: true }));
    const api = createApiClient({ fetch: fetchMock });

    await api.post('/api/rolls', { formula: '1d20+3' });

    const init = fetchMock.mock.calls[0]![1]!;
    expect(init.body).toBe('{"formula":"1d20+3"}');
    expect(new Headers(init.headers).get('content-type')).toBe('application/json');
  });

  it('renvoie undefined pour une réponse 204', async () => {
    const fetchMock = vi.fn<typeof fetch>().mockResolvedValue(new Response(null, { status: 204 }));
    const api = createApiClient({ fetch: fetchMock });

    await expect(api.delete('/api/tokens/t1')).resolves.toBeUndefined();
  });

  it('transforme un Problem Details en ApiError', async () => {
    const problem = { title: 'Accès refusé', status: 403 };
    const fetchMock = vi
      .fn<typeof fetch>()
      .mockResolvedValue(jsonResponse(403, problem, 'application/problem+json'));
    const api = createApiClient({ fetch: fetchMock });

    const error = await api.get('/api/campaigns/c1').catch((e: unknown) => e);

    expect(error).toBeInstanceOf(ApiError);
    expect(error).toMatchObject({ status: 403, message: 'Accès refusé', problem });
  });

  it('produit un message générique quand le corps n’est pas du JSON', async () => {
    const fetchMock = vi
      .fn<typeof fetch>()
      .mockResolvedValue(new Response('boom', { status: 500 }));
    const api = createApiClient({ fetch: fetchMock });

    await expect(api.get('/api/x')).rejects.toThrow('La requête a échoué (HTTP 500)');
  });
});

describe('jeton d’accès', () => {
  it('ajoute l’en-tête Authorization quand un jeton est disponible', async () => {
    const fetchMock = vi.fn<typeof fetch>().mockResolvedValue(jsonResponse(200, {}));
    const api = createApiClient({ fetch: fetchMock, getAccessToken: () => Promise.resolve('abc') });

    await api.get('/api/account');

    expect(new Headers(fetchMock.mock.calls[0]![1]!.headers).get('authorization')).toBe(
      'Bearer abc',
    );
  });

  it('n’ajoute rien pour une requête anonyme et garde un en-tête explicite', async () => {
    const fetchMock = vi
      .fn<typeof fetch>()
      .mockImplementation(() => Promise.resolve(jsonResponse(200, {})));
    const api = createApiClient({ fetch: fetchMock, getAccessToken: () => undefined });

    await api.get('/api/auth/x');
    await api.get('/api/account', { headers: { Authorization: 'Bearer explicite' } });

    expect(new Headers(fetchMock.mock.calls[0]![1]!.headers).has('authorization')).toBe(false);
    expect(new Headers(fetchMock.mock.calls[1]![1]!.headers).get('authorization')).toBe(
      'Bearer explicite',
    );
  });

  it('envoie les requêtes PATCH', async () => {
    const fetchMock = vi.fn<typeof fetch>().mockResolvedValue(jsonResponse(200, {}));
    const api = createApiClient({ fetch: fetchMock });

    await api.patch('/api/account', { displayName: 'Ysolde' });

    expect(fetchMock.mock.calls[0]![1]!.method).toBe('PATCH');
  });
});
