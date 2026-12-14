import { describe, expect, it } from 'vitest';

import { account, stubServer, tokens } from '@/test/fake-server';

import { authStore, getAccessToken, restoreSession, signIn, signOut } from './auth-store';

const authorization = (init: RequestInit) => new Headers(init.headers).get('authorization');

describe('session utilisateur', () => {
  it('se connecte, charge le compte et garde le jeton de renouvellement le temps de l’onglet', async () => {
    stubServer({
      'POST /api/auth/login': () => [200, tokens()],
      'GET /api/account': (_, init) =>
        authorization(init) === 'Bearer access-1' ? [200, account] : [401],
    });

    await signIn('ysolde@exemple.fr', 'motdepasse', false);

    expect(authStore.getState()).toMatchObject({ status: 'authenticated', account });
    expect(sessionStorage.getItem('dk.refreshToken')).toBe('refresh-1');
    expect(localStorage.getItem('dk.refreshToken')).toBeNull();
    await expect(getAccessToken()).resolves.toBe('access-1');
  });

  it('« Rester connecté » conserve le jeton au-delà de l’onglet', async () => {
    stubServer({
      'POST /api/auth/login': () => [200, tokens()],
      'GET /api/account': () => [200, account],
    });

    await signIn('ysolde@exemple.fr', 'motdepasse', true);

    expect(localStorage.getItem('dk.refreshToken')).toBe('refresh-1');
  });

  it('renouvelle le jeton d’accès quand il expire, une seule fois pour plusieurs appels', async () => {
    const server = stubServer({
      'POST /api/auth/login': () => [200, tokens('1', 0)],
      'POST /api/auth/refresh': (body) =>
        (body as { refreshToken: string }).refreshToken === 'refresh-1'
          ? [200, tokens('2')]
          : [401],
      'GET /api/account': () => [200, account],
    });
    await signIn('ysolde@exemple.fr', 'motdepasse', true);

    const [first, second] = await Promise.all([getAccessToken(), getAccessToken()]);

    expect([first, second]).toEqual(['access-2', 'access-2']);
    expect(server.mock.calls.filter(([url]) => (url as string).endsWith('/refresh'))).toHaveLength(
      1,
    );
    expect(localStorage.getItem('dk.refreshToken')).toBe('refresh-2');
  });

  it('reprend la session au chargement si un jeton est conservé', async () => {
    localStorage.setItem('dk.refreshToken', 'refresh-1');
    stubServer({
      'POST /api/auth/refresh': () => [200, tokens('2')],
      'GET /api/account': () => [200, account],
    });

    await restoreSession();

    expect(authStore.getState()).toMatchObject({ status: 'authenticated', account });
  });

  it('oublie un jeton refusé par le serveur et repasse en visiteur', async () => {
    localStorage.setItem('dk.refreshToken', 'perime');
    stubServer({ 'POST /api/auth/refresh': () => [401, { title: 'Invalid' }] });

    await restoreSession();

    expect(authStore.getState().status).toBe('anonymous');
    expect(localStorage.getItem('dk.refreshToken')).toBeNull();
  });

  it('se déconnecte et efface tout', async () => {
    stubServer({
      'POST /api/auth/login': () => [200, tokens()],
      'GET /api/account': () => [200, account],
    });
    await signIn('ysolde@exemple.fr', 'motdepasse', true);

    signOut();

    expect(authStore.getState()).toMatchObject({ status: 'anonymous', account: null });
    expect(localStorage.getItem('dk.refreshToken')).toBeNull();
    await expect(getAccessToken()).resolves.toBeUndefined();
  });
});
