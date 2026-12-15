import { useId, useState, type ReactNode } from 'react';
import { Form } from 'react-aria-components';

import { FormAlert } from '@/features/auth/AuthCard';
import { Button } from '@/shared/ui/Button';

import { describeAccountError, noAccountErrors } from './account-errors';

export interface AccountSectionProps {
  title: string;
  description?: ReactNode;
  submitLabel: string;
  /** Message annoncé après un enregistrement réussi. */
  successMessage: string;
  /** Envoie le formulaire. Une erreur rejetée est traduite et affichée sous les champs. */
  onSubmit: (data: FormData) => Promise<void>;
  children: ReactNode;
}

/**
 * Bloc de la page Profil : un titre de niveau 2 qui nomme la région, un formulaire, une
 * erreur générale (`role="alert"`) et une confirmation (`role="status"`, WCAG 4.1.3).
 * Les champs sont vidés après un succès : un mot de passe ne reste pas affiché.
 */
export function AccountSection({
  title,
  description,
  submitLabel,
  successMessage,
  onSubmit,
  children,
}: AccountSectionProps) {
  const headingId = useId();
  const [errors, setErrors] = useState(noAccountErrors);
  const [success, setSuccess] = useState('');
  const [pending, setPending] = useState(false);

  return (
    <section aria-labelledby={headingId} className="dk-panel dk-account-section">
      <h2 id={headingId}>{title}</h2>
      {description && <p className="dk-subtitle">{description}</p>}
      <Form
        className="dk-stack"
        aria-labelledby={headingId}
        validationErrors={errors.fields}
        onSubmit={(event) => {
          event.preventDefault();
          const form = event.currentTarget;
          setPending(true);
          setErrors(noAccountErrors);
          setSuccess('');
          onSubmit(new FormData(form))
            .then(() => {
              form.reset();
              setSuccess(successMessage);
            })
            .catch((error: unknown) => setErrors(describeAccountError(error)))
            .finally(() => setPending(false));
        }}
      >
        <FormAlert message={errors.form} />
        {children}
        <div className="dk-row">
          <Button type="submit" variant="secondary" isPending={pending}>
            {submitLabel}
          </Button>
          <p role="status" className="dk-form-success">
            {success}
          </p>
        </div>
      </Form>
    </section>
  );
}
