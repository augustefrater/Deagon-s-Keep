import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';

import { authStore } from '@/features/auth/auth-store';
import { account } from '@/test/fake-server';
import { renderApp } from '@/test/render-app';

function signedIn() {
  authStore.setState({ status: 'authenticated', account, accessToken: 'a', expiresAt: Infinity });
}

describe('menu du compte', () => {
  it('mène aux quatre pages', async () => {
    const user = userEvent.setup();
    signedIn();
    const { router } = renderApp('/campagnes');

    for (const [item, path, heading] of [
      ['Profil', '/profil', 'Profil'],
      ['Paramètres', '/parametres', 'Paramètres'],
      ['FAQ', '/faq', 'Foire aux questions'],
      ['Nous contacter', '/contact', 'Nous contacter'],
    ] as const) {
      await user.click(await screen.findByRole('button', { name: 'Compte de Ysolde' }));
      await user.click(await screen.findByRole('menuitem', { name: item }));
      expect(await screen.findByRole('heading', { level: 1, name: heading })).toBeVisible();
      expect(router.state.location.pathname).toBe(path);
    }
  });
});
