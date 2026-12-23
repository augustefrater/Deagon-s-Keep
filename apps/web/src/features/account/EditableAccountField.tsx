import { useEffect, useRef, useState, type ReactNode } from 'react';
import { Form } from 'react-aria-components';

import { FormAlert } from '@/features/auth/AuthCard';
import { Button } from '@/shared/ui/Button';

import { useAccountForm } from './useAccountForm';

export interface EditableAccountFieldProps {
  /** Nom de l'information (« Nom affiché »), repris dans le bouton « Modifier ». */
  label: string;
  value: string;
  /** Aide affichée avec le formulaire ouvert. */
  description?: string;
  successMessage: string;
  onSubmit: (data: FormData) => Promise<void>;
  /** Champs du formulaire, affichés seulement pendant la modification. */
  children: ReactNode;
}

/**
 * Information du compte modifiable sur place : la valeur et un bouton « Modifier ». Le
 * bouton ouvre le formulaire juste en dessous et le focus va au premier champ. Il revient
 * sur le bouton quand on enregistre, annule ou appuie sur Échap (WCAG 2.4.3).
 */
export function EditableAccountField({
  label,
  value,
  description,
  successMessage,
  onSubmit,
  children,
}: EditableAccountFieldProps) {
  const [editing, setEditing] = useState(false);
  const editButton = useRef<HTMLButtonElement>(null);
  const formElement = useRef<HTMLFormElement>(null);
  const restoreFocus = useRef(false);

  const form = useAccountForm(onSubmit, successMessage, () => close());

  function close() {
    restoreFocus.current = true;
    setEditing(false);
  }

  // Échap annule, comme le bouton « Annuler »
  useEffect(() => {
    const element = formElement.current;
    if (!editing || !element) return;
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        event.stopPropagation();
        close();
      }
    };
    element.addEventListener('keydown', onKeyDown);
    return () => element.removeEventListener('keydown', onKeyDown);
  }, [editing]);

  useEffect(() => {
    if (editing) {
      formElement.current?.querySelector('input')?.focus();
    } else if (restoreFocus.current) {
      restoreFocus.current = false;
      editButton.current?.focus();
    }
  }, [editing]);

  return (
    <div className="dk-account-field">
      <div className="dk-account-field__row">
        <p className="dk-account-field__text">
          <span className="dk-account-field__label">{label}</span>
          <span className="dk-account-field__value">{value}</span>
        </p>
        {!editing && (
          <Button
            ref={editButton}
            variant="subtle"
            aria-label={`Modifier : ${label}`}
            onPress={() => {
              form.reset();
              setEditing(true);
            }}
          >
            Modifier
          </Button>
        )}
      </div>
      {editing && (
        <Form
          ref={formElement}
          className="dk-stack dk-account-field__form"
          aria-label={`Modifier : ${label}`}
          validationErrors={form.errors.fields}
          onSubmit={form.onSubmit}
        >
          {description && <p className="dk-field__description">{description}</p>}
          <FormAlert message={form.errors.form} />
          {children}
          <div className="dk-row">
            <Button type="submit" variant="secondary" isPending={form.pending}>
              Enregistrer
            </Button>
            <Button variant="subtle" onPress={close} isDisabled={form.pending}>
              Annuler
            </Button>
          </div>
        </Form>
      )}
      <p role="status" className="dk-form-success">
        {form.success}
      </p>
    </div>
  );
}
