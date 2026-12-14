import { PASSWORD_MIN_LENGTH } from '@dragons-keep/api-client';

/*
 * Messages de validation en français. Sans eux, React Aria affiche ceux du navigateur, dont
 * la langue et la formulation varient. Chaque message dit comment corriger (WCAG 3.3.3).
 */

export function validateEmail(value: string) {
  if (!value.trim()) return 'Saisissez votre adresse email.';
  if (!/^[^\s@]+@[^\s@]+$/.test(value.trim())) {
    return 'Saisissez une adresse email valide, par exemple nom@exemple.fr.';
  }
  return null;
}

export function validateRequiredPassword(value: string) {
  return value ? null : 'Saisissez votre mot de passe.';
}

export function validateNewPassword(value: string) {
  if (!value) return 'Choisissez un mot de passe.';
  if (value.length < PASSWORD_MIN_LENGTH) {
    return `Le mot de passe doit contenir au moins ${PASSWORD_MIN_LENGTH} caractères (${value.length} pour l'instant).`;
  }
  return null;
}
