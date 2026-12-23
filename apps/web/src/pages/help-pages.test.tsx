import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';

import { authStore } from '@/features/auth/auth-store';
import { expectNoAxeViolations } from '@/test/axe';
import { account, stubServer } from '@/test/fake-server';
import { renderApp } from '@/test/render-app';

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
  it('prévient que l’envoi n’est pas encore disponible, dès l’arrivée', async () => {
    renderApp('/contact');

    expect(await screen.findByText(/Page en construction/)).toBeVisible();
    expect(screen.getByText(/Page en construction/).closest('p')).toHaveTextContent(
      /l’envoi de messages n’est pas encore disponible/,
    );
  });

  it('signale les champs manquants sans rien envoyer', async () => {
    const user = userEvent.setup();
    const server = stubServer({});
    const { container } = renderApp('/contact');

    await user.click(await screen.findByRole('button', { name: 'Envoyer le message' }));

    expect(screen.getByLabelText(/Votre nom/)).toHaveAccessibleDescription('Saisissez votre nom.');
    expect(screen.getByRole('textbox', { name: /^Message/ })).toHaveAccessibleDescription(
      /Écrivez votre message\./,
    );
    expect(server).not.toHaveBeenCalled();
    await expectNoAxeViolations(container);
  });

  it('pré-remplit le compte et envoie le message depuis le site', async () => {
    const user = userEvent.setup();
    let received: unknown;
    stubServer({
      'POST /api/contact': (body) => {
        received = body;
        return [204];
      },
    });
    signedIn();
    renderApp('/contact');

    expect(await screen.findByLabelText(/Votre nom/)).toHaveValue('Ysolde');
    expect(screen.getByLabelText(/Votre adresse email/)).toHaveValue(account.email);
    const message = screen.getByRole('textbox', { name: /^Message/ });
    await user.type(message, 'La carte reste noire au chargement.');
    await user.click(screen.getByRole('button', { name: 'Envoyer le message' }));

    expect(await screen.findByText(/Message envoyé/)).toHaveAttribute('role', 'status');
    expect(received).toEqual({
      name: 'Ysolde',
      email: account.email,
      topic: 'question',
      message: 'La carte reste noire au chargement.',
    });
    expect(message).toHaveValue('');
  });

  it('dit que l’envoi n’est pas encore disponible tant que le serveur n’a pas la route', async () => {
    const user = userEvent.setup();
    stubServer({});
    signedIn();
    renderApp('/contact');

    await user.type(
      await screen.findByRole('textbox', { name: /^Message/ }),
      'Bonjour, une question sur les campagnes.',
    );
    await user.click(screen.getByRole('button', { name: 'Envoyer le message' }));

    expect(await screen.findByRole('alert')).toHaveTextContent(/pas encore disponible/);
    expect(screen.getByRole('textbox', { name: /^Message/ })).toHaveValue(
      'Bonjour, une question sur les campagnes.',
    );
  });
});
