import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';

import { authStore } from '@/features/auth/auth-store';
import { expectNoAxeViolations } from '@/test/axe';
import { account } from '@/test/fake-server';
import { renderApp } from '@/test/render-app';

function signedIn() {
  authStore.setState({ status: 'authenticated', account, accessToken: 'a', expiresAt: Infinity });
}

describe('mes campagnes', () => {
  it('envoie un visiteur vers la connexion, puis le ramène ici', async () => {
    authStore.setState({ status: 'anonymous' });
    const { router } = renderApp('/campagnes');

    await waitFor(() => expect(router.state.location.pathname).toBe('/connexion'));
    expect(router.state.location.state).toEqual({ from: '/campagnes' });
  });

  it('liste les campagnes et marque l’onglet de navigation courant', async () => {
    signedIn();
    const { container } = renderApp('/campagnes');

    const list = await screen.findByRole('list', { name: 'Campagnes' });
    expect(within(list).getAllByRole('link')).toHaveLength(8);
    expect(screen.getByRole('status')).toHaveTextContent('8 campagnes');
    expect(screen.getByRole('link', { name: 'Campagnes' })).toHaveAttribute('aria-current', 'page');
    await expectNoAxeViolations(container);
  });

  it('filtre par recherche et annonce le nombre de résultats', async () => {
    const user = userEvent.setup();
    signedIn();
    renderApp('/campagnes');

    await user.type(
      await screen.findByRole('searchbox', { name: 'Rechercher une campagne' }),
      'crypte',
    );

    expect(screen.getByRole('status')).toHaveTextContent('1 campagne');
    expect(
      screen.getByRole('link', {
        name: 'La Crypte du Roi-Liche. D&D 5e (2024) · Maître du jeu · 4 joueurs. Dernière partie le 5 décembre 2026',
      }),
    ).toHaveAttribute('href', '/campagnes/demo');
  });

  it('combine les filtres et les réinitialise', async () => {
    const user = userEvent.setup();
    signedIn();
    renderApp('/campagnes');

    // jsdom simule un petit écran : le panneau est replié et s'ouvre par son titre
    const toggle = await screen.findByRole('button', { name: 'Filtres' });
    expect(toggle).toHaveAttribute('aria-expanded', 'false');
    await user.click(toggle);
    const roles = screen.getByRole('group', { name: 'Mon rôle' });
    await user.click(within(roles).getByRole('checkbox', { name: 'Maître du jeu' }));
    const systems = screen.getByRole('group', { name: 'Système de jeu' });
    await user.click(within(systems).getByRole('checkbox', { name: 'Pathfinder 2e' }));

    expect(screen.getByRole('status')).toHaveTextContent('1 campagne');

    await user.click(screen.getByRole('button', { name: 'Réinitialiser les filtres' }));
    expect(screen.getByRole('status')).toHaveTextContent('8 campagnes');
  });

  it('dit clairement quand rien ne correspond', async () => {
    const user = userEvent.setup();
    signedIn();
    renderApp('/campagnes');

    await user.type(await screen.findByRole('searchbox'), 'zzz');

    expect(screen.getByRole('status')).toHaveTextContent(
      'Aucune campagne ne correspond à ces critères.',
    );
  });
});
