import { describe, expect, it, vi } from 'vitest';

import { createApiClient } from './api-client.ts';
import { createAuthApi } from './auth.ts';

function ok(body: unknown) {
  return new Response(JSON.stringify(body), {
    status: 200,
    headers: { 'content-type': 'application/json' },
  });
}

describe('createAuthApi', () => {
  it('appelle les routes du serveur avec les bons corps', async () => {
    const fetchMock = vi.fn<typeof fetch>().mockImplementation(() => Promise.resolve(ok({})));
    const auth = createAuthApi(createApiClient({ fetch: fetchMock }));

    await auth.register({ email: 'a@b.c', password: 'secret123', displayName: 'Ysolde' });
    await auth.login({ email: 'a@b.c', password: 'secret123' });
    await auth.refresh('r1');
    await auth.getAccount('t1');

    const calls = fetchMock.mock.calls.map(([url, init]) => [url, init?.method, init?.body]);
    expect(calls).toEqual([
      [
        '/api/auth/register',
        'POST',
        '{"email":"a@b.c","password":"secret123","displayName":"Ysolde"}',
      ],
      ['/api/auth/login', 'POST', '{"email":"a@b.c","password":"secret123"}'],
      ['/api/auth/refresh', 'POST', '{"refreshToken":"r1"}'],
      ['/api/account', 'GET', null],
    ]);
    expect(new Headers(fetchMock.mock.calls[3]![1]!.headers).get('authorization')).toBe(
      'Bearer t1',
    );
  });

  it('appelle les routes du compte connecté avec les bons corps', async () => {
    const fetchMock = vi.fn<typeof fetch>().mockImplementation(() => Promise.resolve(ok({})));
    const auth = createAuthApi(createApiClient({ fetch: fetchMock }));

    await auth.updateProfile('Ysolde la Sage');
    await auth.changeEmail({ newEmail: 'n@b.c', currentPassword: 'secret123' });
    await auth.changePassword({ currentPassword: 'secret123', newPassword: 'nouveau123' });
    await auth.deleteAccount('secret123');

    const calls = fetchMock.mock.calls.map(([url, init]) => [url, init?.method, init?.body]);
    expect(calls).toEqual([
      ['/api/account', 'PATCH', '{"displayName":"Ysolde la Sage"}'],
      ['/api/account/email', 'PUT', '{"newEmail":"n@b.c","currentPassword":"secret123"}'],
      [
        '/api/account/password',
        'PUT',
        '{"currentPassword":"secret123","newPassword":"nouveau123"}',
      ],
      ['/api/account', 'DELETE', '{"currentPassword":"secret123"}'],
    ]);
  });
});
