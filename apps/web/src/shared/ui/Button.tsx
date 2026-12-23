import type { Ref } from 'react';
import {
  Button as AriaButton,
  Link as AriaLink,
  type ButtonProps as AriaButtonProps,
  type LinkProps as AriaLinkProps,
} from 'react-aria-components';

/**
 * - `primary` : jaune, l'action principale d'un écran (une seule par zone).
 * - `secondary` : pastille sombre, actions courantes (« Connexion », « Valider »).
 * - `subtle` : pastille bleue, navigation et actions de moindre poids (« Inscription »).
 * - `danger` : action destructrice et définitive (« Supprimer mon compte »).
 */
export type Variant = 'primary' | 'secondary' | 'subtle' | 'danger';

function classes(variant: Variant, extra?: string) {
  return ['dk-button', `dk-button--${variant}`, extra].filter(Boolean).join(' ');
}

export interface ButtonProps extends Omit<AriaButtonProps, 'className'> {
  variant?: Variant;
  className?: string;
  /** Pour rendre le focus au bouton (React 19 : `ref` est une prop comme les autres). */
  ref?: Ref<HTMLButtonElement>;
}

/**
 * Bouton de la charte. Basé sur React Aria : clavier, pointeur, tactile et états
 * (data-pressed, data-focus-visible...) sont gérés par la bibliothèque.
 */
export function Button({ variant = 'primary', className, ...props }: ButtonProps) {
  return <AriaButton {...props} className={classes(variant, className)} />;
}

export interface LinkButtonProps extends Omit<AriaLinkProps, 'className'> {
  variant?: Variant;
  className?: string;
}

/** Lien qui a l'apparence d'un bouton (navigation, pas action). */
export function LinkButton({ variant = 'primary', className, ...props }: LinkButtonProps) {
  return <AriaLink {...props} className={classes(variant, className)} />;
}
