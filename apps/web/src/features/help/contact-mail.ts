/** Sujets proposés dans le formulaire de contact (clé : valeur du champ, valeur : libellé). */
export const contactTopics = {
  question: 'Question sur l’utilisation',
  bug: 'Problème technique',
  accessibility: 'Accessibilité',
  account: 'Compte et connexion',
  suggestion: 'Suggestion',
  other: 'Autre',
} as const;

export type ContactTopic = keyof typeof contactTopics;

export interface ContactMessage {
  name: string;
  email: string;
  topic: ContactTopic;
  message: string;
}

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
 * Lien `mailto:` avec le sujet et le corps pré-remplis. Le serveur n'a pas de route d'envoi :
 * le message part de la messagerie de l'utilisateur, qui garde une copie et la main sur l'envoi.
 */
export function buildContactMailto(to: string, { name, email, topic, message }: ContactMessage) {
  const subject = `[Dragon's Keep] ${contactTopics[topic]}`;
  const body = [message.trim(), '', '--', `${name.trim()} <${email.trim()}>`].join('\n');
  // encodeURIComponent et non URLSearchParams : les espaces doivent devenir %20, pas « + »
  return `mailto:${to}?subject=${encodeURIComponent(subject)}&body=${encodeURIComponent(body)}`;
}
