import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';

import { preferencesStore } from '@/features/preferences/preferences-store';
import { expectNoAxeViolations } from '@/test/axe';
import { renderApp } from '@/test/render-app';

describe('page Paramètres', () => {
  it('applique chaque réglage à toute l’application, et les rétablit', async () => {
    const user = userEvent.setup();
    const { container } = renderApp('/parametres');

    const contrast = await screen.findByRole('switch', { name: 'Contraste renforcé' });
    expect(contrast).toHaveAccessibleDescription(/Fonds noirs/);
    expect(screen.getAllByRole('switch')).toHaveLength(7);
    await expectNoAxeViolations(container);

    await user.click(contrast);
    await user.click(screen.getByRole('switch', { name: 'Texte en gras' }));

    expect(contrast).toBeChecked();
    expect(document.documentElement).toHaveAttribute('data-high-contrast');
    expect(document.documentElement).toHaveAttribute('data-bold-text');
    expect(preferencesStore.getState()).toMatchObject({ highContrast: true, boldText: true });

    await user.click(screen.getByRole('button', { name: 'Rétablir les réglages par défaut' }));

    expect(contrast).not.toBeChecked();
    expect(document.documentElement).not.toHaveAttribute('data-high-contrast');
    await waitFor(() => expect(document.body).toHaveTextContent('Réglages par défaut rétablis.'));
  });

  it('se règle au clavier', async () => {
    const user = userEvent.setup();
    renderApp('/parametres');

    const underline = await screen.findByRole('switch', { name: 'Souligner tous les liens' });
    underline.focus();
    await user.keyboard(' ');

    expect(document.documentElement).toHaveAttribute('data-underline-links');
  });
});
