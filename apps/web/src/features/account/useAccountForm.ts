import { useState, type FormEvent } from 'react';

import { describeAccountError, noAccountErrors } from './account-errors';

/**
 * État commun des formulaires du compte : envoi, erreurs traduites, confirmation.
 * `onSuccess` reçoit le formulaire, pour le vider ou le refermer.
 */
export function useAccountForm(
  submit: (data: FormData) => Promise<void>,
  successMessage: string,
  onSuccess?: (form: HTMLFormElement) => void,
) {
  const [errors, setErrors] = useState(noAccountErrors);
  const [success, setSuccess] = useState('');
  const [pending, setPending] = useState(false);

  function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    setPending(true);
    setErrors(noAccountErrors);
    setSuccess('');
    submit(new FormData(form))
      .then(() => {
        setSuccess(successMessage);
        onSuccess?.(form);
      })
      .catch((error: unknown) => setErrors(describeAccountError(error)))
      .finally(() => setPending(false));
  }

  function reset() {
    setErrors(noAccountErrors);
    setSuccess('');
  }

  return { errors, success, pending, onSubmit, reset };
}
