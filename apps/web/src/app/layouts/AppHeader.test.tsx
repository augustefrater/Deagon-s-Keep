import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { createMemoryRouter, RouterProvider } from 'react-router';
import { describe, expect, it, vi } from 'vitest';

import { expectNoAxeViolations } from '@/test/axe';

import { AppHeader, type AppHeaderProps } from './AppHeader';

function renderHeader(props: AppHeaderProps, url = '/') {
  const router = createMemoryRouter([{ path: '*', element: <AppHeader {...props} /> }], {
    initialEntries: [url],
  });
  return render(<RouterProvider router={router} />);
}

describe('en-tête', () => {
  it('propose inscription et connexion à un visiteur, sans navigation de compte', async () => {
    const { container } = renderHeader({ user: null });

    expect(screen.getByRole('link', { name: "Dragon's Keep" })).toHaveAttribute('href', '/');
    expect(screen.getByRole('link', { name: 'Inscription' })).toHaveAttribute(
      'href',
      '/inscription',
    );
    expect(screen.getByRole('link', { name: 'Connexion' })).toHaveAttribute('href', '/connexion');
    expect(screen.queryByRole('navigation')).not.toBeInTheDocument();
    await expectNoAxeViolations(container);
  });

  it('montre la navigation et marque la page courante pour un joueur connecté', async () => {
    const { container } = renderHeader({ user: { displayName: 'Corentin' } }, '/campagnes');

    const nav = screen.getByRole('navigation', { name: 'Navigation principale' });
    expect(within(nav).getByRole('link', { name: 'Campagnes' })).toHaveAttribute(
      'aria-current',
      'page',
    );
    expect(within(nav).getByRole('link', { name: 'Personnages' })).not.toHaveAttribute(
      'aria-current',
    );
    expect(screen.queryByRole('link', { name: 'Connexion' })).not.toBeInTheDocument();
    await expectNoAxeViolations(container);
  });

  it('ouvre le menu du compte au clavier et déclenche la déconnexion', async () => {
    const user = userEvent.setup();
    const onLogout = vi.fn();
    renderHeader({ user: { displayName: 'Corentin' }, onLogout });

    const trigger = screen.getByRole('button', { name: 'Compte de Corentin' });
    trigger.focus();
    await user.keyboard('{Enter}');

    const menu = await screen.findByRole('menu', { name: 'Compte de Corentin' });
    expect(
      within(menu)
        .getAllByRole('menuitem')
        .map((item) => item.textContent),
    ).toEqual(['Profil', 'Paramètres', 'FAQ', 'Nous contacter', 'Se déconnecter']);

    await user.click(within(menu).getByRole('menuitem', { name: 'Se déconnecter' }));
    expect(onLogout).toHaveBeenCalledOnce();
  });

  it('referme le menu avec Échap et rend le focus au bouton', async () => {
    const user = userEvent.setup();
    renderHeader({ user: { displayName: 'Corentin' } });

    const trigger = screen.getByRole('button', { name: 'Compte de Corentin' });
    await user.click(trigger);
    await screen.findByRole('menu');
    await user.keyboard('{Escape}');

    await waitFor(() => expect(screen.queryByRole('menu')).not.toBeInTheDocument());
    await waitFor(() => expect(trigger).toHaveFocus());
  });
});
