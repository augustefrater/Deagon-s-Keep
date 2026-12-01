import { Audience } from '@dragons-keep/api-client';
import { act, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';

import { expectNoAxeViolations } from '@/test/axe';
import { renderApp } from '@/test/render-app';

// jsdom n'a pas de WebGL : le canvas PixiJS est remplacé, la vue textuelle reste réelle
vi.mock('@/features/map/MapCanvas', () => ({
  default: () => <div data-testid="map-canvas" />,
}));

describe('accueil', () => {
  it('a un titre de document, un lien d’évitement et aucune violation axe', async () => {
    const { container } = renderApp('/');

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Bienvenue à la table' }),
    ).toBeVisible();
    expect(document.title).toBe("Accueil · Dragon's Keep");
    expect(screen.getByRole('link', { name: 'Aller au contenu' })).toHaveAttribute(
      'href',
      '#contenu',
    );
    await expectNoAxeViolations(container);
  });

  it('refuse un identifiant vide, puis ouvre la vue MJ et y place le focus', async () => {
    const user = userEvent.setup();
    const { router } = renderApp('/');

    await user.click(await screen.findByRole('button', { name: 'Ouvrir la vue MJ' }));
    expect(await screen.findByText('Saisissez un identifiant de campagne.')).toBeVisible();
    expect(router.state.location.pathname).toBe('/');

    await user.type(screen.getByRole('textbox', { name: /Identifiant de la campagne/ }), 'demo');
    await user.click(screen.getByRole('button', { name: 'Ouvrir la vue MJ' }));

    const heading = await screen.findByRole('heading', { level: 1, name: 'Vue MJ' });
    expect(router.state.location.pathname).toBe('/campagnes/demo/mj');
    await waitFor(() => expect(heading).toHaveFocus());
    expect(document.title).toBe("Vue MJ · Dragon's Keep");
  });

  it('ne déplace pas le focus au premier chargement', async () => {
    renderApp('/');

    await screen.findByRole('heading', { level: 1, name: 'Bienvenue à la table' });
    expect(document.body).toHaveFocus();
  });

  it('affiche une page introuvable pour une adresse inconnue', async () => {
    renderApp('/nulle-part');

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Page introuvable' }),
    ).toBeVisible();
  });
});

describe('vue MJ', () => {
  it('rejoint la session en audience MJ et affiche les pions cachés aux joueurs', async () => {
    const { connections } = renderApp('/campagnes/demo/mj', (connection) => {
      connection.invokeResult = () =>
        Promise.resolve({
          campaignId: 'demo',
          sequence: 1,
          tokens: [{ id: 't1', name: 'Assassin', x: 2, y: 0, hiddenFromPlayers: true }],
        });
    });

    expect(await screen.findByText('Assassin, case C1 (caché aux joueurs)')).toBeVisible();
    expect(screen.getByRole('status')).toHaveTextContent('En direct');
    expect(connections.at(-1)!.invocations[0]).toEqual({
      method: 'JoinSession',
      args: ['demo', Audience.GameMaster],
    });
    expect(screen.getByRole('link', { name: /Ouvrir la vue joueurs/ })).toHaveAttribute(
      'href',
      '/campagnes/demo/table',
    );
  });
});

describe('vue joueurs', () => {
  it('demande l’audience joueurs et suit les messages du serveur', async () => {
    const { connections, container } = renderApp('/campagnes/demo/table', (connection) => {
      connection.invokeResult = () =>
        Promise.resolve({
          campaignId: 'demo',
          sequence: 4,
          tokens: [{ id: 't1', name: 'Gobelin', x: 0, y: 0 }],
        });
    });

    expect(await screen.findByText('Gobelin, case A1')).toBeVisible();
    const connection = connections.at(-1)!;
    expect(connection.invocations[0]?.args).toEqual(['demo', Audience.Players]);

    act(() => connection.emit('TokenMoved', { sequence: 5, tokenId: 't1', x: 3, y: 1 }));
    expect(await screen.findByText('Gobelin, case D2')).toBeVisible();

    act(() => connection.emit('TokenRemoved', { sequence: 6, tokenId: 't1' }));
    expect(await screen.findByText('Aucun pion visible.')).toBeVisible();

    await expectNoAxeViolations(container);
  });

  it('affiche la reconnexion puis revient en direct', async () => {
    const { connections } = renderApp('/campagnes/demo/table', (connection) => {
      connection.invokeResult = () =>
        Promise.resolve({ campaignId: 'demo', sequence: 1, tokens: [] });
    });
    await screen.findByText('En direct');
    const connection = connections.at(-1)!;

    act(() => connection.simulateReconnecting());
    expect(screen.getByRole('status')).toHaveTextContent('Connexion perdue, reconnexion…');

    act(() => connection.simulateReconnected());
    expect(await screen.findByText('En direct')).toBeVisible();
    expect(connection.invocations).toHaveLength(2);
  });
});
