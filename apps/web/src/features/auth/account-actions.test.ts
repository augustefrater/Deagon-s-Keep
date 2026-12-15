import { describe, expect, it } from 'vitest';

import { account, stubServer, tokens } from '@/test/fake-server';

import {
  authStore,
  changeEmail,
  changePassword,
  deleteAccount,
  getAccessToken,
  signIn,
  updateDisplayName,
} from './auth-store';

const authorization = (init: RequestInit) => new Headers(init.headers).get('authorization');

describe('actions du compte connecté', () => {
  it('modifie le nom affiché avec le jeton de la session', async () => {
    stubServer({
      'POST /api/auth/login': () => [200, tokens()],
      'GET /api/account': () => [200, account],
      'PATCH /api/account': (body, init) =>
        authorization(init) === 'Bearer access-1'
          ? [200, { ...account, ...(body as object) }]
          : [401],
    });
    await signIn(account.email, 'motdepasse', false);

    await updateDisplayName('Ysolde la Sage');

    expect(authStore.getState().account?.displayName).toBe('Ysolde la Sage');
  });

  it('garde la session après un changement de mot de passe, au même endroit', async () => {
    stubServer({
      'POST /api/auth/login': () => [200, tokens()],
      'GET /api/account': () => [200, account],
      'PUT /api/account/password': () => [200, tokens('2')],
    });
    await signIn(account.email, 'motdepasse', true);

    await changePassword({ currentPassword: 'motdepasse', newPassword: 'nouveau-secret' });

    expect(localStorage.getItem('dk.refreshToken')).toBe('refresh-2');
    expect(sessionStorage.getItem('dk.refreshToken')).toBeNull();
    await expect(getAccessToken()).resolves.toBe('access-2');
  });

  it('recharge le compte après un changement d’email', async () => {
    let email = account.email;
    stubServer({
      'POST /api/auth/login': () => [200, tokens()],
      'GET /api/account': () => [200, { ...account, email }],
      'PUT /api/account/email': (body) => {
        email = (body as { newEmail: string }).newEmail;
        return [200, tokens('2')];
      },
    });
    await signIn(account.email, 'motdepasse', false);

    await changeEmail({ newEmail: 'ysolde@dragons.fr', currentPassword: 'motdepasse' });

    expect(authStore.getState().account?.email).toBe('ysolde@dragons.fr');
    expect(sessionStorage.getItem('dk.refreshToken')).toBe('refresh-2');
  });

  it('supprime le compte puis ferme la session', async () => {
    stubServer({
      'POST /api/auth/login': () => [200, tokens()],
      'GET /api/account': () => [200, account],
      'DELETE /api/account': (body) =>
        (body as { currentPassword: string }).currentPassword === 'motdepasse' ? [204] : [400],
    });
    await signIn(account.email, 'motdepasse', true);

    await deleteAccount('motdepasse');

    expect(authStore.getState()).toMatchObject({ status: 'anonymous', account: null });
    expect(localStorage.getItem('dk.refreshToken')).toBeNull();
  });
});
