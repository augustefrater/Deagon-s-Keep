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

  it('affiche le nom et l’email, chacun avec son bouton Modifier', async () => {
    signedIn();
    const { container } = renderApp('/profil');

    const info = await screen.findByRole('region', { name: 'Informations du compte' });
    expect(info).toHaveTextContent('Nom affichéYsolde');
    expect(info).toHaveTextContent(`Adresse email${account.email}`);
    expect(within(info).getByRole('button', { name: 'Modifier : Nom affiché' })).toBeVisible();
    expect(within(info).getByRole('button', { name: 'Modifier : Adresse email' })).toBeVisible();
    expect(within(info).queryByRole('textbox')).toBeNull();
    await expectNoAxeViolations(container);
  });

  it('modifie le nom sur place, l’annonce et met à jour l’en-tête', async () => {
    const user = userEvent.setup();
    stubServer({
      'PATCH /api/account': (body) => [200, { ...account, ...(body as object) }],
    });
    signedIn();
    const { container } = renderApp('/profil');

    await user.click(await screen.findByRole('button', { name: 'Modifier : Nom affiché' }));
    const field = screen.getByRole('textbox', { name: /Nouveau nom affiché/ });
    expect(field).toHaveFocus();
    expect(field).toHaveValue('Ysolde');
    await expectNoAxeViolations(container);

    await user.clear(field);
    await user.type(field, '  Ysolde la Sage ');
    await user.click(screen.getByRole('button', { name: 'Enregistrer' }));

    expect(await screen.findByText('Nom affiché enregistré.')).toHaveAttribute('role', 'status');
    expect(screen.queryByRole('textbox', { name: /Nouveau nom affiché/ })).toBeNull();
    expect(screen.getByRole('button', { name: 'Modifier : Nom affiché' })).toHaveFocus();
    expect(screen.getByRole('button', { name: 'Compte de Ysolde la Sage' })).toBeVisible();
  });

  it('annule avec le bouton ou Échap et rend le focus au bouton Modifier', async () => {
    const user = userEvent.setup();
    const server = stubServer({});
    signedIn();
    renderApp('/profil');

    const edit = await screen.findByRole('button', { name: 'Modifier : Adresse email' });
    await user.click(edit);
    expect(screen.getByRole('textbox', { name: /Nouvelle adresse email/ })).toHaveFocus();
    await user.click(screen.getByRole('button', { name: 'Annuler' }));
    expect(screen.queryByRole('textbox', { name: /Nouvelle adresse email/ })).toBeNull();
    expect(screen.getByRole('button', { name: 'Modifier : Adresse email' })).toHaveFocus();

    await user.keyboard('{Enter}');
    await user.keyboard('{Escape}');
    expect(screen.queryByRole('textbox', { name: /Nouvelle adresse email/ })).toBeNull();
    expect(screen.getByRole('button', { name: 'Modifier : Adresse email' })).toHaveFocus();
    expect(server).not.toHaveBeenCalled();
  });

  it('change l’email avec le mot de passe actuel et affiche la nouvelle adresse', async () => {
    const user = userEvent.setup();
    let email = account.email;
    stubServer({
      'PUT /api/account/email': (body) => {
        email = (body as { newEmail: string }).newEmail;
        return [200, { tokenType: 'Bearer', accessToken: 'b', expiresIn: 900, refreshToken: 'r' }];
      },
      'GET /api/account': () => [200, { ...account, email }],
    });
    signedIn();
    renderApp('/profil');

    await user.click(await screen.findByRole('button', { name: 'Modifier : Adresse email' }));
    await user.type(
      screen.getByRole('textbox', { name: /Nouvelle adresse email/ }),
      'y@dragons.fr',
    );
    const form = screen.getByRole('form', { name: 'Modifier : Adresse email' });
    await user.type(within(form).getByLabelText(/Mot de passe actuel/), 'motdepasse');
    await user.click(within(form).getByRole('button', { name: 'Enregistrer' }));

    expect(await screen.findByText('Adresse email modifiée.')).toBeVisible();
    expect(screen.getByRole('region', { name: 'Informations du compte' })).toHaveTextContent(
      'Adresse emaily@dragons.fr',
    );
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
