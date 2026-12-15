import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';

import { authStore } from '@/features/auth/auth-store';
import { openExternal } from '@/shared/browser/open-external';
import { expectNoAxeViolations } from '@/test/axe';
import { account } from '@/test/fake-server';
import { renderApp } from '@/test/render-app';

vi.mock('@/shared/browser/open-external', () => ({ openExternal: vi.fn() }));

function signedIn() {
  authStore.setState({ status: 'authenticated', account, accessToken: 'a', expiresAt: Infinity });
}

describe('page FAQ', () => {
  it('ouvre une réponse en accordéon', async () => {
    const user = userEvent.setup();
    const { container } = renderApp('/faq');

    const question = await screen.findByRole('button', {
      name: 'J’ai oublié mon mot de passe, que faire ?',
    });
    expect(question).toHaveAttribute('aria-expanded', 'false');
    expect(question.closest('h3')).not.toBeNull();
    await expectNoAxeViolations(container);

    await user.click(question);

    expect(question).toHaveAttribute('aria-expanded', 'true');
    expect(screen.getByText(/La réinitialisation par email n’est pas encore/)).toBeVisible();
    expect(screen.getAllByRole('link', { name: 'Nous contacter' })[0]).toHaveAttribute(
      'href',
      '/contact',
    );
  });
});

describe('page Nous contacter', () => {
  it('signale les champs manquants sans ouvrir la messagerie', async () => {
    const user = userEvent.setup();
    const { container } = renderApp('/contact');

    await user.click(await screen.findByRole('button', { name: 'Préparer le message' }));

    expect(screen.getByLabelText(/Votre nom/)).toHaveAccessibleDescription('Saisissez votre nom.');
    expect(screen.getByRole('textbox', { name: /^Message/ })).toHaveAccessibleDescription(
      /Écrivez votre message\./,
    );
    expect(openExternal).not.toHaveBeenCalled();
    await expectNoAxeViolations(container);
  });

  it('pré-remplit le compte et prépare le message dans la messagerie', async () => {
    const user = userEvent.setup();
    signedIn();
    renderApp('/contact');

    expect(await screen.findByLabelText(/Votre nom/)).toHaveValue('Ysolde');
    expect(screen.getByLabelText(/Votre adresse email/)).toHaveValue(account.email);
    await user.type(
      screen.getByRole('textbox', { name: /^Message/ }),
      'La carte reste noire au chargement.',
    );
    await user.click(screen.getByRole('button', { name: 'Préparer le message' }));

    expect(openExternal).toHaveBeenCalledTimes(1);
    const url = vi.mocked(openExternal).mock.calls[0]![0];
    expect(url).toMatch(/^mailto:contact@dragons-keep\.example\?subject=/);
    expect(decodeURIComponent(url)).toContain('La carte reste noire au chargement.');
    expect(await screen.findByRole('status')).toHaveTextContent(/Votre messagerie s’ouvre/);
  });
});
