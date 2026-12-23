import { ApiError, type ContactTopic } from '@dragons-keep/api-client';

/** Sujets proposés dans le formulaire de contact (clé envoyée au serveur, libellé affiché). */
export const contactTopics: Record<ContactTopic, string> = {
  question: 'Question sur l’utilisation',
  bug: 'Problème technique',
  accessibility: 'Accessibilité',
  account: 'Compte et connexion',
  suggestion: 'Suggestion',
  other: 'Autre',
};

/** Longueur minimale du message : assez pour décrire une demande, sans être bloquante. */
export const CONTACT_MESSAGE_MIN_LENGTH = 10;

export function validateContactMessage(value: string) {
  const length = value.trim().length;
  if (length === 0) return 'Écrivez votre message.';
  if (length < CONTACT_MESSAGE_MIN_LENGTH) {
    return `Décrivez votre demande en au moins ${CONTACT_MESSAGE_MIN_LENGTH} caractères (${length} pour l’instant).`;
  }
  return null;
}

/**
 * Message d'erreur d'envoi. Tant que le serveur n'a pas la route `POST /api/contact`, il
 * répond 404 (ou 405) : on le dit clairement au lieu d'afficher une erreur générique.
 */
export function describeContactError(error: unknown): string {
  if (error instanceof ApiError) {
    if ([404, 405, 501].includes(error.status)) {
      return 'L’envoi de messages n’est pas encore disponible. Réessayez dans quelques jours.';
    }
    if (error.status === 429) {
      return 'Trop de messages envoyés. Patientez quelques minutes avant de réessayer.';
    }
    if (error.status < 500) {
      return 'Le message a été refusé. Vérifiez les champs puis réessayez.';
    }
  }
  return 'Le serveur ne répond pas. Votre message n’est pas perdu : réessayez dans quelques instants.';
}
