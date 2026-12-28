import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';

import { expectNoAxeViolations } from '@/test/axe';
import { renderApp } from '@/test/render-app';

describe('page Crédits', () => {
  it('s’ouvre depuis le pied de page et cite les sources et les licences', async () => {
    const user = userEvent.setup();
    const { container } = renderApp('/connexion');
    await user.click(await screen.findByRole('link', { name: 'Crédits des images et des icônes' }));

    expect(await screen.findByRole('heading', { level: 1, name: 'Crédits' })).toBeInTheDocument();
    const artworks = screen.getByRole('region', { name: 'Peintures' });
    expect(within(artworks).getByRole('link', { name: 'The Mountain Ford' })).toHaveAttribute(
      'href',
      'https://www.metmuseum.org/art/collection/search/10496',
    );
    expect(screen.getByText(/Icônes de Lorc et Delapouite/)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'CC BY 3.0' })).toBeInTheDocument();
    await expectNoAxeViolations(container);
  });
});
