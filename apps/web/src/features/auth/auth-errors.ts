import { ApiError } from '@dragons-keep/api-client';

/** Champs des formulaires de connexion et d'inscription (attribut `name`). */
export type AuthField = 'email' | 'password' | 'displayName';

/**
 * Codes d'erreur d'ASP.NET Identity renvoyés en clés de ValidationProblem, traduits pour
 * l'utilisateur et rattachés au champ concerné (WCAG 3.3.1 et 3.3.3).
 */
const identityErrors: Record<string, [AuthField, string]> = {
  DuplicateEmail: ['email', 'Un compte existe déjà avec cette adresse email.'],
  DuplicateUserName: ['email', 'Un compte existe déjà avec cette adresse email.'],
  InvalidEmail: ['email', 'Saisissez une adresse email valide, par exemple nom@exemple.fr.'],
  InvalidUserName: ['email', 'Saisissez une adresse email valide, par exemple nom@exemple.fr.'],
  PasswordTooShort: ['password', 'Le mot de passe doit contenir au moins 8 caractères.'],
  PasswordRequiresUniqueChars: ['password', 'Le mot de passe est trop simple.'],
  displayName: ['displayName', 'Le nom affiché doit contenir entre 1 et 50 caractères.'],
};

export interface AuthErrorMessages {
  /** Erreurs à afficher sous chaque champ, au format attendu par `<Form validationErrors>`. */
  fields: Partial<Record<AuthField, string>>;
  /** Erreur générale, affichée en tête du formulaire. */
  form: string | null;
}

export function describeAuthError(
  error: unknown,
  context: 'login' | 'register',
): AuthErrorMessages {
  if (error instanceof ApiError) {
    if (error.status === 401 && context === 'login') {
      return { fields: {}, form: 'Adresse email ou mot de passe incorrect.' };
    }
    if (error.status === 400 && error.problem?.errors) {
      const fields: AuthErrorMessages['fields'] = {};
      for (const code of Object.keys(error.problem.errors)) {
        const known = identityErrors[code];
        if (known) fields[known[0]] ??= known[1];
      }
      if (Object.keys(fields).length > 0) {
        return {
          fields,
          form: 'Le formulaire contient des erreurs, corrigez les champs signalés.',
        };
      }
    }
    if (error.status < 500) {
      return { fields: {}, form: 'La demande a été refusée. Vérifiez les informations saisies.' };
    }
  }
  return {
    fields: {},
    form: 'Le serveur ne répond pas. Réessayez dans quelques instants.',
  };
}

/** Valeur texte d'un champ de formulaire (chaîne vide si absent). */
export function formText(data: FormData, name: string): string {
  const value = data.get(name);
  return typeof value === 'string' ? value : '';
}
