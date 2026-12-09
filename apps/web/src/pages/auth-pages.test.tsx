import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';

import { authStore } from '@/features/auth/auth-store';
import { expectNoAxeViolations } from '@/test/axe';
import { account, stubServer, tokens } from '@/test/fake-server';
import { renderApp } from '@/test/render-app';

describe('connexion', () => {
  it('connecte le joueur, affiche son menu de compte et ouvre ses campagnes', async () => {
    const user = userEvent.setup();
    stubServer({
      'POST /api/auth/login': () => [200, tokens()],
      'GET /api/account': () => [200, account],
    });
    const { router, container } = renderApp('/connexion');

    await screen.findByRole('heading', { level: 1, name: 'Connexion' });
    await expectNoAxeViolations(container);
    await user.type(screen.getByRole('textbox', { name: /Adresse email/ }), account.email);
    await user.type(screen.getByLabelText(/Mot de passe/), 'motdepasse');
    await user.click(screen.getByRole('checkbox', { name: 'Rester connecté sur cet appareil' }));
    await user.click(screen.getByRole('button', { name: 'Se connecter' }));

    await waitFor(() => expect(router.state.location.pathname).toBe('/campagnes'));
    expect(screen.getByRole('button', { name: 'Compte de Ysolde' })).toBeVisible();
    expect(screen.queryByRole('link', { name: 'Connexion' })).not.toBeInTheDocument();
    expect(localStorage.getItem('dk.refreshToken')).toBe('refresh-1');
  });

  it('signale des identifiants refusés sans quitter la page', async () => {
    const user = userEvent.setup();
    stubServer({ 'POST /api/auth/login': () => [401, { title: 'Invalid email or password.' }] });
    const { router } = renderApp('/connexion');

    await user.type(await screen.findByRole('textbox', { name: /Adresse email/ }), account.email);
    await user.type(screen.getByLabelText(/Mot de passe/), 'mauvais');
    await user.click(screen.getByRole('button', { name: 'Se connecter' }));

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Adresse email ou mot de passe incorrect.',
    );
    expect(router.state.location.pathname).toBe('/connexion');
  });

  it('renvoie un joueur déjà connecté vers ses campagnes', async () => {
    authStore.setState({ status: 'authenticated', account, accessToken: 'a', expiresAt: Infinity });
    const { router } = renderApp('/connexion');

    await waitFor(() => expect(router.state.location.pathname).toBe('/campagnes'));
  });
});

describe('inscription', () => {
  it('crée le compte puis connecte le joueur', async () => {
    const user = userEvent.setup();
    const server = stubServer({
      'POST /api/auth/register': () => [201, account],
      'POST /api/auth/login': () => [200, tokens()],
      'GET /api/account': () => [200, account],
    });
    const { router, container } = renderApp('/inscription');

    await screen.findByRole('heading', { level: 1, name: 'Inscription' });
    await expectNoAxeViolations(container);
    await user.type(screen.getByRole('textbox', { name: /Nom affiché/ }), '  Ysolde ');
    await user.type(screen.getByRole('textbox', { name: /Adresse email/ }), account.email);
    await user.type(screen.getByLabelText(/^Mot de passe/), 'motdepasse');
    await user.type(screen.getByLabelText(/Confirmation du mot de passe/), 'motdepasse');
    await user.click(screen.getByRole('button', { name: 'Créer mon compte' }));

    await waitFor(() => expect(router.state.location.pathname).toBe('/campagnes'));
    const registerCall = server.mock.calls.find(([url]) => (url as string).endsWith('/register'));
    expect(JSON.parse(registerCall![1]!.body as string)).toEqual({
      displayName: 'Ysolde',
      email: account.email,
      password: 'motdepasse',
    });
  });

  it('refuse deux mots de passe différents avant tout appel au serveur', async () => {
    const user = userEvent.setup();
    const server = stubServer({});
    renderApp('/inscription');

    await user.type(await screen.findByRole('textbox', { name: /Nom affiché/ }), 'Ysolde');
    await user.type(screen.getByRole('textbox', { name: /Adresse email/ }), account.email);
    await user.type(screen.getByLabelText(/^Mot de passe/), 'motdepasse');
    await user.type(screen.getByLabelText(/Confirmation du mot de passe/), 'autrechose');
    await user.click(screen.getByRole('button', { name: 'Créer mon compte' }));

    expect(await screen.findByText('Les deux mots de passe ne sont pas identiques.')).toBeVisible();
    expect(server).not.toHaveBeenCalled();
  });

  it('rattache une adresse déjà utilisée au champ email', async () => {
    const user = userEvent.setup();
    stubServer({
      'POST /api/auth/register': () => [
        400,
        { title: 'Validation', errors: { DuplicateEmail: ['Email taken'] } },
      ],
    });
    renderApp('/inscription');

    await user.type(await screen.findByRole('textbox', { name: /Nom affiché/ }), 'Ysolde');
    const email = screen.getByRole('textbox', { name: /Adresse email/ });
    await user.type(email, account.email);
    await user.type(screen.getByLabelText(/^Mot de passe/), 'motdepasse');
    await user.type(screen.getByLabelText(/Confirmation du mot de passe/), 'motdepasse');
    await user.click(screen.getByRole('button', { name: 'Créer mon compte' }));

    expect(
      await screen.findByText('Un compte existe déjà avec cette adresse email.'),
    ).toBeVisible();
    expect(email).toHaveAttribute('aria-invalid', 'true');
    expect(screen.getByRole('alert')).toHaveTextContent('corrigez les champs signalés');
  });
});

describe('déconnexion', () => {
  it('ferme la session depuis le menu du compte', async () => {
    const user = userEvent.setup();
    authStore.setState({ status: 'authenticated', account, accessToken: 'a', expiresAt: Infinity });
    const { router } = renderApp('/');

    // L'accueil renvoie un joueur connecté vers ses campagnes
    await waitFor(() => expect(router.state.location.pathname).toBe('/campagnes'));
    await user.click(await screen.findByRole('button', { name: 'Compte de Ysolde' }));
    await user.click(await screen.findByRole('menuitem', { name: 'Se déconnecter' }));

    expect(await screen.findByRole('link', { name: 'Connexion' })).toBeVisible();
    expect(authStore.getState().status).toBe('anonymous');
  });
});
