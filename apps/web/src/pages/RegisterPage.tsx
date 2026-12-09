import { DISPLAY_NAME_MAX_LENGTH, PASSWORD_MIN_LENGTH } from '@dragons-keep/api-client';
import { useState } from 'react';
import { Form, Link } from 'react-aria-components';
import { useNavigate } from 'react-router';

import { paths } from '@/app/paths';
import { describeAuthError, formText, type AuthErrorMessages } from '@/features/auth/auth-errors';
import { register } from '@/features/auth/auth-store';
import { AuthCard, FormAlert } from '@/features/auth/AuthCard';
import { useRedirectTarget } from '@/features/auth/useRedirectTarget';
import { validateEmail, validateNewPassword } from '@/features/auth/validators';
import { Button } from '@/shared/ui/Button';
import { Checkbox } from '@/shared/ui/Checkbox';
import { TextField } from '@/shared/ui/TextField';

const noErrors: AuthErrorMessages = { fields: {}, form: null };

export function RegisterPage() {
  const navigate = useNavigate();
  const target = useRedirectTarget();
  const [errors, setErrors] = useState(noErrors);
  const [pending, setPending] = useState(false);
  const [password, setPassword] = useState('');

  return (
    <AuthCard
      title="Inscription"
      footer={
        <>
          Déjà un compte ?{' '}
          <Link href={paths.login()} className="dk-button dk-button--subtle">
            Connexion
          </Link>
        </>
      }
    >
      <Form
        className="dk-stack"
        aria-label="Inscription"
        validationErrors={errors.fields}
        onSubmit={(event) => {
          event.preventDefault();
          const data = new FormData(event.currentTarget);
          setPending(true);
          setErrors(noErrors);
          register(
            {
              displayName: formText(data, 'displayName').trim(),
              email: formText(data, 'email'),
              password: formText(data, 'password'),
            },
            data.has('remember'),
          )
            .then(() => navigate(target, { replace: true }))
            .catch((error: unknown) => setErrors(describeAuthError(error, 'register')))
            .finally(() => setPending(false));
        }}
      >
        <FormAlert message={errors.form} />
        <TextField
          label="Nom affiché"
          description="Visible par les autres joueurs de vos campagnes."
          name="displayName"
          autoComplete="nickname"
          maxLength={DISPLAY_NAME_MAX_LENGTH}
          isRequired
          validate={(value) => (value.trim() ? null : 'Saisissez un nom affiché.')}
        />
        <TextField
          label="Adresse email"
          name="email"
          type="email"
          autoComplete="email"
          isRequired
          validate={validateEmail}
        />
        <TextField
          label="Mot de passe"
          description={`Au moins ${PASSWORD_MIN_LENGTH} caractères.`}
          name="password"
          type="password"
          autoComplete="new-password"
          isRequired
          validate={validateNewPassword}
          value={password}
          onChange={setPassword}
        />
        <TextField
          label="Confirmation du mot de passe"
          name="passwordConfirmation"
          type="password"
          autoComplete="new-password"
          isRequired
          validate={(value) =>
            !value
              ? 'Saisissez de nouveau le mot de passe.'
              : value === password
                ? null
                : 'Les deux mots de passe ne sont pas identiques.'
          }
        />
        <Checkbox name="remember" value="1">
          Rester connecté sur cet appareil
        </Checkbox>
        <div className="dk-auth__actions">
          <Button type="submit" variant="secondary" isPending={pending}>
            Créer mon compte
          </Button>
        </div>
      </Form>
    </AuthCard>
  );
}
