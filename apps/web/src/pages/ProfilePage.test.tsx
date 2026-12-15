import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';

import { authStore } from '@/features/auth/auth-store';
import { expectNoAxeViolations } from '@/test/axe';
import { account, stubServer } from '@/test/fake-server';
import { renderApp } from '@/test/render-app';

function signedIn() {
  authStore.setState({ status: 'authenticated', account, accessToken: 'a', expiresAt: Infinity });
}

describe('page Profil', () => {
  it('est réservée aux joueurs connectés', async () => {
    authStore.setState({ status: 'anonymous' });
    const { router } = renderApp('/profil');

    await waitFor(() => expect(router.state.location.pathname).toBe('/connexion'));
  });

  it('modifie le nom affiché, l’annonce et met à jour l’en-tête', async () => {
    const user = userEvent.setup();
    stubServer({
      'PATCH /api/account': (body) => [200, { ...account, ...(body as object) }],
    });
    signedIn();
    const { container } = renderApp('/profil');

    const section = await screen.findByRole('region', { name: 'Nom affiché' });
    await expectNoAxeViolations(container);
    await user.type(within(section).getByLabelText(/Nouveau nom affiché/), '  Ysolde la Sage ');
    await user.click(within(section).getByRole('button', { name: 'Enregistrer le nom' }));

    expect(await within(section).findByRole('status')).toHaveTextContent('Nom affiché enregistré.');
    expect(screen.getByRole('button', { name: 'Compte de Ysolde la Sage' })).toBeVisible();
    expect(within(section).getByLabelText(/Nouveau nom affiché/)).toHaveValue('');
  });

  it('rattache le refus du mot de passe actuel à son champ', async () => {
    const user = userEvent.setup();
    stubServer({
      'PUT /api/account/password': () => [
        400,
        { status: 400, errors: { currentPassword: ['The current password is incorrect.'] } },
      ],
    });
    signedIn();
    renderApp('/profil');

    const section = await screen.findByRole('region', { name: 'Mot de passe' });
    await user.type(within(section).getByLabelText(/Mot de passe actuel/), 'faux-secret');
    await user.type(within(section).getByLabelText(/^Nouveau mot de passe/), 'nouveau-secret');
    await user.type(within(section).getByLabelText(/Confirmation/), 'nouveau-secret');
    await user.click(within(section).getByRole('button', { name: 'Changer le mot de passe' }));

    const field = within(section).getByLabelText(/Mot de passe actuel/);
    await waitFor(() => expect(field).toHaveAttribute('aria-invalid', 'true'));
    expect(field).toHaveAccessibleDescription(/Mot de passe actuel incorrect/);
    expect(within(section).getByRole('alert')).toHaveTextContent(/corrigez les champs/);
  });

  it('refuse une confirmation différente du nouveau mot de passe sans appeler le serveur', async () => {
    const user = userEvent.setup();
    const server = stubServer({});
    signedIn();
    renderApp('/profil');

    const section = await screen.findByRole('region', { name: 'Mot de passe' });
    await user.type(within(section).getByLabelText(/Mot de passe actuel/), 'secret-actuel');
    await user.type(within(section).getByLabelText(/^Nouveau mot de passe/), 'nouveau-secret');
    await user.type(within(section).getByLabelText(/Confirmation/), 'autre-secret');
    await user.click(within(section).getByRole('button', { name: 'Changer le mot de passe' }));

    expect(within(section).getByLabelText(/Confirmation/)).toHaveAccessibleDescription(
      'Les deux mots de passe ne sont pas identiques.',
    );
    expect(server).not.toHaveBeenCalled();
  });

  it('confirme la suppression dans une boîte de dialogue, puis déconnecte', async () => {
    const user = userEvent.setup();
    stubServer({ 'DELETE /api/account': () => [204] });
    signedIn();
    const { router } = renderApp('/profil');

    const open = await screen.findByRole('button', { name: 'Supprimer mon compte' });
    await user.click(open);
    const dialog = await screen.findByRole('alertdialog', { name: 'Supprimer votre compte ?' });
    await expectNoAxeViolations(dialog);

    // Annuler ferme sans rien supprimer et rend le focus au bouton
    await user.click(within(dialog).getByRole('button', { name: 'Annuler' }));
    await waitFor(() => expect(screen.queryByRole('alertdialog')).toBeNull());
    expect(open).toHaveFocus();

    await user.click(open);
    const confirm = await screen.findByRole('alertdialog');
    await user.type(within(confirm).getByLabelText(/Mot de passe actuel/), 'motdepasse');
    await user.click(within(confirm).getByRole('button', { name: 'Supprimer définitivement' }));

    await waitFor(() => expect(router.state.location.pathname).toBe('/'));
    expect(authStore.getState().status).toBe('anonymous');
    await waitFor(() => expect(document.body).toHaveTextContent('Votre compte a été supprimé.'));
  });
});
