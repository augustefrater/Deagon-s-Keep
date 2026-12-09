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

describe('tableau de bord MJ', () => {
  it('présente la carte actuelle et mène à chaque sous-page', async () => {
    signedIn();
    const { container } = renderApp('/campagnes/demo');

    expect(
      await screen.findByRole('heading', { level: 1, name: 'La Crypte du Roi-Liche' }),
    ).toBeVisible();
    expect(screen.getByText('La Cascade aux Deux Ponts')).toBeVisible();
    expect(screen.getByRole('link', { name: 'Ouvrir la table' })).toHaveAttribute(
      'href',
      '/campagnes/demo/mj',
    );
    const tiles = screen.getByRole('list', { name: 'Préparation de la partie' });
    expect(
      within(tiles)
        .getAllByRole('link')
        .map((link) => link.getAttribute('href')),
    ).toEqual([
      '/campagnes/demo/cartes',
      '/campagnes/demo/joueurs',
      '/campagnes/demo/pnj',
      '/campagnes/demo/musique',
    ]);
    expect(within(tiles).getByRole('link', { name: 'Joueurs, 4 personnages' })).toBeVisible();
    await expectNoAxeViolations(container);
  });

  it('change la carte actuelle et l’annonce', async () => {
    const user = userEvent.setup();
    signedIn();
    renderApp('/campagnes/demo/cartes');

    await user.click(
      await screen.findByRole('button', { name: 'Afficher Taverne du Griffon Ivre' }),
    );

    expect(screen.queryByRole('button', { name: 'Afficher Taverne du Griffon Ivre' })).toBeNull();
    await waitFor(() =>
      expect(document.body).toHaveTextContent(
        'Taverne du Griffon Ivre est maintenant la carte actuelle.',
      ),
    );
  });

  it('donne les points de vie des joueurs sous forme de jauge accessible', async () => {
    signedIn();
    const { container } = renderApp('/campagnes/demo/joueurs');

    const sylas = await screen.findByRole('article', { name: 'Sylas' });
    expect(within(sylas).getByRole('meter', { name: 'PV' })).toHaveAttribute(
      'aria-valuetext',
      '9 sur 33',
    );
    expect(within(sylas).getByRole('list', { name: 'États' })).toHaveTextContent('Empoisonné');
    expect(
      within(screen.getByRole('article', { name: 'Brannoc' })).getByRole('meter'),
    ).toHaveAttribute('aria-valuetext', '44 sur 44, plus 5 temporaires');
    await expectNoAxeViolations(container);
  });

  it('liste les PNJ et les listes de lecture', async () => {
    signedIn();
    renderApp('/campagnes/demo/pnj');
    expect(await screen.findByRole('article', { name: 'Capitaine gobelin' })).toBeVisible();
  });

  it('affiche les listes de lecture sans lecture automatique', async () => {
    signedIn();
    const { container } = renderApp('/campagnes/demo/musique');
    expect(await screen.findByRole('heading', { level: 2, name: 'Combat' })).toBeVisible();
    expect(container.querySelector('audio, video')).toBeNull();
  });
});
