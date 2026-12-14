import { useState } from 'react';
import { Form, Link } from 'react-aria-components';
import { useNavigate } from 'react-router';

import { paths } from '@/app/paths';
import { describeAuthError, formText, type AuthErrorMessages } from '@/features/auth/auth-errors';
import { signIn } from '@/features/auth/auth-store';
import { AuthCard, FormAlert } from '@/features/auth/AuthCard';
import { useRedirectTarget } from '@/features/auth/useRedirectTarget';
import { validateEmail, validateRequiredPassword } from '@/features/auth/validators';
import { Button } from '@/shared/ui/Button';
import { Checkbox } from '@/shared/ui/Checkbox';
import { TextField } from '@/shared/ui/TextField';

const noErrors: AuthErrorMessages = { fields: {}, form: null };

export function LoginPage() {
  const navigate = useNavigate();
  const target = useRedirectTarget();
  const [errors, setErrors] = useState(noErrors);
  const [pending, setPending] = useState(false);

  return (
    <AuthCard
      title="Connexion"
      footer={
        <>
          Pas encore de compte ?{' '}
          <Link href={paths.register()} className="dk-button dk-button--subtle">
            Inscription
          </Link>
        </>
      }
    >
      <Form
        className="dk-stack"
        aria-label="Connexion"
        validationErrors={errors.fields}
        onSubmit={(event) => {
          event.preventDefault();
          const data = new FormData(event.currentTarget);
          setPending(true);
          setErrors(noErrors);
          signIn(formText(data, 'email'), formText(data, 'password'), data.has('remember'))
            .then(() => navigate(target, { replace: true }))
            .catch((error: unknown) => setErrors(describeAuthError(error, 'login')))
            .finally(() => setPending(false));
        }}
      >
        <FormAlert message={errors.form} />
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
          name="password"
          type="password"
          autoComplete="current-password"
          isRequired
          validate={validateRequiredPassword}
        />
        <Checkbox name="remember" value="1">
          Rester connecté sur cet appareil
        </Checkbox>
        <div className="dk-auth__actions">
          <Button type="submit" variant="secondary" isPending={pending}>
            Se connecter
          </Button>
        </div>
      </Form>
    </AuthCard>
  );
}
