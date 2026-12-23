import { ApiError } from '@dragons-keep/api-client';

/** Champs des formulaires de la page Profil (attribut `name`, aligné sur le serveur). */
export type AccountField = 'displayName' | 'newEmail' | 'newPassword' | 'currentPassword';

export interface AccountErrorMessages {
  /** Erreurs à afficher sous chaque champ, au format attendu par `<Form validationErrors>`. */
  fields: Partial<Record<AccountField, string>>;
  /** Erreur générale, affichée en tête du formulaire. */
  form: string | null;
}

/**
 * Clés de ValidationProblem renvoyées par `/api/account` (codes d'ASP.NET Identity et
 * noms de champs), traduites et rattachées au champ concerné (WCAG 3.3.1 et 3.3.3).
 */
const serverErrors: Record<string, [AccountField, string]> = {
  currentPassword: [
    'currentPassword',
    'Mot de passe actuel incorrect. Après plusieurs essais, le compte est bloqué 15 minutes.',
  ],
  PasswordMismatch: [
    'currentPassword',
    'Mot de passe actuel incorrect. Après plusieurs essais, le compte est bloqué 15 minutes.',
  ],
  DuplicateEmail: ['newEmail', 'Un compte existe déjà avec cette adresse email.'],
  DuplicateUserName: ['newEmail', 'Un compte existe déjà avec cette adresse email.'],
  InvalidEmail: ['newEmail', 'Saisissez une adresse email valide, par exemple nom@exemple.fr.'],
  InvalidUserName: ['newEmail', 'Saisissez une adresse email valide, par exemple nom@exemple.fr.'],
  PasswordTooShort: ['newPassword', 'Le mot de passe doit contenir au moins 8 caractères.'],
  PasswordRequiresUniqueChars: ['newPassword', 'Le mot de passe est trop simple.'],
  displayName: ['displayName', 'Le nom affiché doit contenir entre 1 et 50 caractères.'],
};

export const noAccountErrors: AccountErrorMessages = { fields: {}, form: null };

export function describeAccountError(error: unknown): AccountErrorMessages {
  if (error instanceof ApiError) {
    if (error.status === 400 && error.problem?.errors) {
      const fields: AccountErrorMessages['fields'] = {};
      for (const code of Object.keys(error.problem.errors)) {
        const known = serverErrors[code];
        if (known) fields[known[0]] ??= known[1];
      }
      if (Object.keys(fields).length > 0) {
        return {
          fields,
          form: 'Le formulaire contient des erreurs, corrigez les champs signalés.',
        };
      }
    }
    if (error.status === 401) {
      return { fields: {}, form: 'Votre session a expiré. Reconnectez-vous puis réessayez.' };
    }
    if (error.status < 500) {
      return { fields: {}, form: 'La demande a été refusée. Vérifiez les informations saisies.' };
    }
  }
  return { fields: {}, form: 'Le serveur ne répond pas. Réessayez dans quelques instants.' };
}
