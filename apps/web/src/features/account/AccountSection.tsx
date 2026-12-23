import { useId, type ReactNode } from 'react';
import { Form } from 'react-aria-components';

import { FormAlert } from '@/features/auth/AuthCard';
import { Button } from '@/shared/ui/Button';

import { useAccountForm } from './useAccountForm';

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
  const form = useAccountForm(onSubmit, successMessage, (element) => element.reset());

  return (
    <section aria-labelledby={headingId} className="dk-panel dk-account-section">
      <h2 id={headingId}>{title}</h2>
      {description && <p className="dk-subtitle">{description}</p>}
      <Form
        className="dk-stack"
        aria-labelledby={headingId}
        validationErrors={form.errors.fields}
        onSubmit={form.onSubmit}
      >
        <FormAlert message={form.errors.form} />
        {children}
        <div className="dk-row">
          <Button type="submit" variant="secondary" isPending={form.pending}>
            {submitLabel}
          </Button>
          <p role="status" className="dk-form-success">
            {form.success}
          </p>
        </div>
      </Form>
    </section>
  );
}
