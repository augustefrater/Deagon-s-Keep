import { DISPLAY_NAME_MAX_LENGTH, PASSWORD_MIN_LENGTH } from '@dragons-keep/api-client';
import { useState } from 'react';
import { useNavigate } from 'react-router';

import { paths } from '@/app/paths';
import { AccountSection } from '@/features/account/AccountSection';
import { DeleteAccountDialog } from '@/features/account/DeleteAccountDialog';
import { EditableAccountField } from '@/features/account/EditableAccountField';
import { formText } from '@/features/auth/auth-errors';
import {
  changeEmail,
  changePassword,
  deleteAccount,
  updateDisplayName,
  useAuth,
} from '@/features/auth/auth-store';
import {
  validateEmail,
  validateNewPassword,
  validateRequiredPassword,
} from '@/features/auth/validators';
import { useAnnounce } from '@/shared/a11y/Announcer';
import { PageHeading } from '@/shared/a11y/PageHeading';
import { TextField } from '@/shared/ui/TextField';

/** Champ « mot de passe actuel », redemandé par le serveur pour les actions sensibles. */
function CurrentPasswordField() {
  return (
    <TextField
      label="Mot de passe actuel"
      name="currentPassword"
      type="password"
      autoComplete="current-password"
      isRequired
      validate={validateRequiredPassword}
    />
  );
}

/**
 * Page Profil : nom affiché et email (modifiables sur place), mot de passe et suppression du
 * compte. Chaque formulaire est indépendant, branché sur les routes `/api/account` du serveur.
 */
export function ProfilePage() {
  const account = useAuth((state) => state.account);
  const navigate = useNavigate();
  const announce = useAnnounce();
  const [newPassword, setNewPassword] = useState('');

  if (!account) return null;

  return (
    <div className="dk-stack dk-page">
      <PageHeading>Profil</PageHeading>
      <section aria-labelledby="profil-informations" className="dk-panel dk-account-section">
        <h2 id="profil-informations">Informations du compte</h2>
        <div className="dk-account-fields">
          <EditableAccountField
            label="Nom affiché"
            value={account.displayName}
            description="Visible par les autres joueurs de vos campagnes."
            successMessage="Nom affiché enregistré."
            onSubmit={(data) => updateDisplayName(formText(data, 'displayName').trim())}
          >
            <TextField
              label="Nouveau nom affiché"
              name="displayName"
              autoComplete="nickname"
              defaultValue={account.displayName}
              maxLength={DISPLAY_NAME_MAX_LENGTH}
              isRequired
              validate={(value) => (value.trim() ? null : 'Saisissez un nom affiché.')}
            />
          </EditableAccountField>
          <EditableAccountField
            label="Adresse email"
            value={account.email}
            description="Elle sert à vous connecter. Vos autres appareils seront déconnectés."
            successMessage="Adresse email modifiée."
            onSubmit={(data) =>
              changeEmail({
                newEmail: formText(data, 'newEmail').trim(),
                currentPassword: formText(data, 'currentPassword'),
              })
            }
          >
            <TextField
              label="Nouvelle adresse email"
              name="newEmail"
              type="email"
              autoComplete="email"
              isRequired
              validate={validateEmail}
            />
            <CurrentPasswordField />
          </EditableAccountField>
        </div>
      </section>

      <AccountSection
        title="Mot de passe"
        description="Vos autres appareils seront déconnectés."
        submitLabel="Changer le mot de passe"
        successMessage="Mot de passe modifié."
        onSubmit={async (data) => {
          await changePassword({
            currentPassword: formText(data, 'currentPassword'),
            newPassword: formText(data, 'newPassword'),
          });
          setNewPassword('');
        }}
      >
        <CurrentPasswordField />
        <TextField
          label="Nouveau mot de passe"
          description={`Au moins ${PASSWORD_MIN_LENGTH} caractères.`}
          name="newPassword"
          type="password"
          autoComplete="new-password"
          isRequired
          validate={validateNewPassword}
          value={newPassword}
          onChange={setNewPassword}
        />
        <TextField
          label="Confirmation du nouveau mot de passe"
          name="newPasswordConfirmation"
          type="password"
          autoComplete="new-password"
          isRequired
          validate={(value) =>
            !value
              ? 'Saisissez de nouveau le mot de passe.'
              : value === newPassword
                ? null
                : 'Les deux mots de passe ne sont pas identiques.'
          }
        />
      </AccountSection>

      <section aria-labelledby="profil-suppression" className="dk-panel dk-account-section">
        <h2 id="profil-suppression">Supprimer le compte</h2>
        <p className="dk-subtitle">
          Efface définitivement votre compte. Vous ne pourrez plus vous connecter avec cette
          adresse.
        </p>
        <DeleteAccountDialog
          onDelete={async (currentPassword) => {
            await deleteAccount(currentPassword);
            announce('Votre compte a été supprimé.');
            void navigate(paths.home(), { replace: true });
          }}
        />
      </section>
    </div>
  );
}
