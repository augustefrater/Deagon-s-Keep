import { useState } from 'react';
import { Dialog, DialogTrigger, Form, Heading, Modal, ModalOverlay } from 'react-aria-components';

import { FormAlert } from '@/features/auth/AuthCard';
import { formText } from '@/features/auth/auth-errors';
import { validateRequiredPassword } from '@/features/auth/validators';
import { Button } from '@/shared/ui/Button';
import { TextField } from '@/shared/ui/TextField';

import { describeAccountError, noAccountErrors } from './account-errors';

export interface DeleteAccountDialogProps {
  onDelete: (currentPassword: string) => Promise<void>;
}

/**
 * Suppression du compte : action définitive, donc confirmée dans une boîte de dialogue
 * (`alertdialog`) qui redemande le mot de passe (WCAG 3.3.4). React Aria piège le focus
 * dans la boîte, la ferme avec Échap et rend le focus au bouton qui l'a ouverte.
 */
export function DeleteAccountDialog({ onDelete }: DeleteAccountDialogProps) {
  const [errors, setErrors] = useState(noAccountErrors);
  const [pending, setPending] = useState(false);

  return (
    <DialogTrigger onOpenChange={() => setErrors(noAccountErrors)}>
      <Button variant="danger">Supprimer mon compte</Button>
      <ModalOverlay isDismissable={!pending} className="dk-modal-overlay">
        <Modal className="dk-modal">
          <Dialog role="alertdialog" className="dk-dialog">
            {({ close }) => (
              <Form
                className="dk-stack"
                validationErrors={errors.fields}
                onSubmit={(event) => {
                  event.preventDefault();
                  setPending(true);
                  setErrors(noAccountErrors);
                  onDelete(formText(new FormData(event.currentTarget), 'currentPassword'))
                    .catch((error: unknown) => setErrors(describeAccountError(error)))
                    .finally(() => setPending(false));
                }}
              >
                <Heading slot="title">Supprimer votre compte ?</Heading>
                <p>
                  Votre compte et vos informations seront effacés définitivement. Cette action ne
                  peut pas être annulée.
                </p>
                <FormAlert message={errors.form} />
                <TextField
                  label="Mot de passe actuel"
                  description="Pour confirmer qu’il s’agit bien de vous."
                  name="currentPassword"
                  type="password"
                  autoComplete="current-password"
                  isRequired
                  validate={validateRequiredPassword}
                />
                <div className="dk-row dk-dialog__actions">
                  <Button variant="secondary" onPress={close} isDisabled={pending}>
                    Annuler
                  </Button>
                  <Button type="submit" variant="danger" isPending={pending}>
                    Supprimer définitivement
                  </Button>
                </div>
              </Form>
            )}
          </Dialog>
        </Modal>
      </ModalOverlay>
    </DialogTrigger>
  );
}
